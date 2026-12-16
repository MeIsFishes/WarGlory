"""Reload a point policy for a recorded decision or a paired match in the Windows simulator."""
import argparse
from contextlib import contextmanager, nullcontext
import gzip
import hashlib
import io
from pathlib import Path
import socket
import struct
import subprocess
import sys
import time

import orjson
import torch

sys.path.append(str(Path(__file__).resolve().parents[1] / "TransformerCommon~"))
from evaluation_batch import run_batched_pairs

from encoding import (ATTACKS_RECEIVED_FEATURE, CACHE_SCHEMA, CELL_LAYOUT, FEATURES, KINDS,
                      FLYING_FEATURE, CAVALRY_FEATURE, MAGICAL_FEATURE, RADIUS,
                      Episode, compatible_encoder, encoder_sha256, vocabulary)
from policy import PointPolicy, predict
from prepare import atomic_json
from replay import LIVE_SCHEMA, REWARD_VERSION, TRAINING_REPLAY_SCHEMAS, decision_steps, policy_command, policy_episode, verify_matches


LEGACY_ENCODER_SHA256 = "6181d226aef398740c4a1be8c8c31b5bac0583eeb7975e07d1410b81a127a02d"
PRE_DEFER_ENCODER_SHA256 = "90a574f8bf3e12c696278dbc08140419791cc74e47f5fa90814b27cbc5388353"
CELL_V1_ENCODER_SHA256 = "a6923c3eb8d3f511b6ba37ca21273475c7c6a5f9cb7d115ac1f8bc3810f07172"
WINDOW_ENCODERS = {
    "d323f7572df9df7a0c57116ee63fb33d5ff197fd52d375221f9ccaa143f46458",
    "2ceb12211b54a03e273de9cd8bc1cc1f51c532e7ce140aa02196e772718e93ff",
}


FORECAST_V1_ENCODERS = {
    "1cf2471d1ef141db493004ed9609ad390159408388903b5f71eba6b30d4f96fd",
    "15d5a2278b0f98cec6fc78cc70c400cccb34105bd151797ce95e71536a2b15b7",
    "c8f1edcd07fd2dbd3c054aee197691811c871b4c8a0602342dbb45c92d44bc20",
    "e2cbf76774ca75442efae9a1ca1dd1cdfc376c7bb2629898446a360090ff9c94",
    "c2bc7979aba76aeb02e31bc6295e8d48deb51f736fff685621b04247680ea5c4",
}


def checkpoint_vocabulary(catalog, global_input, old_cells, old_forecast):
    names = ["<pad>", "<cell>"]
    names.extend(sorted({"unit/" + u["id"] for u in catalog}))
    names.extend(sorted({"attack/" + a["id"] for u in catalog for a in u["attacks"]}))
    names.extend(sorted({"skill/" + a["id"] for u in catalog for a in u["skills"]}))
    if global_input:
        names[1] = "<global>"
    if old_forecast:
        names.append("<end-turn>")
    elif not old_cells:
        abilities = [name for name in names if name.startswith(("attack/", "skill/"))]
        names.extend(["<end-turn>", "release/none", *("release/" + name for name in abilities)])
        for prefix, family, key in (("cast/", "skills", "mode"), ("type/", "skills", "type"),
                                    ("damage/", "attacks", "damageType")):
            names.extend(sorted({prefix + a[key] for u in catalog for a in u[family] if a.get(key)}))
    return {name: index for index, name in enumerate(names)}


class Policy:
    def __init__(self, checkpoint, device):
        raw = checkpoint.read_bytes()
        self.sha = hashlib.sha256(raw).hexdigest()
        self.device = torch.device(device)
        saved = torch.load(io.BytesIO(raw), map_location=self.device, weights_only=True)
        self.identity = saved["identity"]
        layout = self.identity.get("inputLayout")
        signature = self.identity["encoderSha256"]
        global_input = layout is None and signature == LEGACY_ENCODER_SHA256
        old_cells = global_input or (layout == "cells-v1" and signature in (PRE_DEFER_ENCODER_SHA256, CELL_V1_ENCODER_SHA256))
        old_windows = layout == "unit-window5-releases-v1" and signature in WINDOW_ENCODERS
        old_board = layout == "board-selection-local5-releases-v1" and signature in {
            "41c9cf52dfa0462a04d6bbe63ff781db9038b3340aa9869ba53d78b81d681553",
            "cbeb2eed3a93a7db61f283b76fd9cc04257be926611492b3e49c4c2a56791f5d",
            "547b992a7a316c42566c2d204255041d664c944e102bd6c6b33af67b1e78487c",
        }
        old_forecast = layout == "board-selection-local5-forecasts-v1" and signature in FORECAST_V1_ENCODERS
        old_shared = (layout == "board-selection-local10-shared-forecasts-v2" and
                      signature == "3686b738eb69aa4aea4c7935ea3ad47a9c05e63e95d22c90b0fef01f24565f1e")
        old_ids = old_cells or old_windows or old_board or old_forecast
        self.transferred = old_ids or old_shared
        if (not self.transferred and (layout != CELL_LAYOUT or not compatible_encoder(signature)) or
                not global_input and self.identity.get("trainingRewardVersion") not in (2, REWARD_VERSION)):
            raise ValueError("Input encoder differs from training")
        catalog = self.identity["catalog"]
        old_vocab = self.identity["vocab"]
        vocab = vocabulary(catalog)
        expected = checkpoint_vocabulary(catalog, global_input, old_cells, old_forecast) if old_ids else vocab
        if old_vocab != expected:
            raise ValueError("Checkpoint vocabulary differs from its input layout")
        weights = saved["weights"]
        if old_cells:
            weights = {k: v for k, v in weights.items() if not k.startswith(("route.", "terrain.", "tile.", "cell_choice."))}
            old_features = weights["features.weight"]
            features = old_features.new_zeros((old_features.size(0), FEATURES))
            features[:, :old_features.size(1)] = old_features
            weights["features.weight"] = features
            weights["offset.weight"] = old_features[:, 1:3].clone()
            for key in ("weight", "bias"):
                weights["landing_choice."+key] = weights["actor_choice."+key].clone()
            kinds = weights["choice_kind.weight"]
            if len(kinds) not in (len(KINDS), len(KINDS)+1):
                raise ValueError("Unknown checkpoint action vocabulary")
            weights["choice_kind.weight"] = kinds[:len(KINDS)].clone()
        if old_ids:
            old_names = weights["names.weight"]
            end_name = "<global>" if global_input else "<cell>" if old_cells else "<end-turn>"
            # Collapse the old ID rows once. No per-unit or per-attack parameters survive.
            shared = old_names.new_zeros((len(vocab), old_names.size(1)))
            for name, index in vocab.items():
                if name in ("<unit>", "<attack>"):
                    prefix = name[1:-1] + "/"
                    rows = [i for key, i in old_vocab.items() if key.startswith(prefix)]
                    if rows:
                        shared[index] = old_names[rows].mean(0)
                else:
                    source = end_name if name == "<end-turn>" else name
                    if global_input and name == "<cell>":
                        source = "<global>"
                    shared[index] = old_names[old_vocab[source]]
            weights["names.weight"] = shared
            if not old_board and not old_forecast:
                weights["end_query"] = old_names[old_vocab[end_name]].clone()
            if not old_forecast:
                weights["features.weight"][:, ATTACKS_RECEIVED_FEATURE] = 0
            weights["features.weight"][:, [FLYING_FEATURE, CAVALRY_FEATURE, MAGICAL_FEATURE]] = 0
            # Offsets, the first six geometry inputs and the skill radius used to be divided by five.
            scale = RADIUS / 5
            weights["offset.weight"] *= scale
            weights["geometry.weight"][:, :6] *= scale
            weights["features.weight"][:, 35] *= scale
        if self.transferred:
            self.identity = dict(self.identity, vocab=vocab, inputLayout=CELL_LAYOUT,
                                 encoderSha256=encoder_sha256(), trainingRewardVersion=REWARD_VERSION)
        torch.set_num_threads(2)
        torch.backends.mha.set_fastpath_enabled(False)
        self.model = PointPolicy(len(self.identity["vocab"]), **self.identity["network"],
                                 decoder_version=self.identity["format"]).to(self.device)
        if old_ids and not old_forecast:
            # Keep old action scores independent of the new channels until they receive gradients.
            weights["forecast.weight"] = weights["geometry.weight"].clone()
            weights["forecast.bias"] = weights["geometry.bias"].clone()
            weights["forecast_out.weight"] = torch.zeros_like(self.model.forecast_out.weight)
        self.model.load_state_dict(weights)
        self.model.eval()
        self.rollout = None

    def prepare_rollout(self):
        if self.device.type == "cuda" and self.rollout is None:
            from cuda_rollout import CudaRollout
            self.rollout = CudaRollout(self.model, self.device)

    def episode(self, initial):
        return policy_episode(initial, self.identity)

    def begin(self, initial, seed, side, game=None):
        if game is not None and self.identity["catalog"] != initial["catalog"]:
            raise ValueError("Opponent unit/ability definitions differ from this episode")
        self.prepare_rollout()
        return game if game is not None else self.episode(initial)

    def decide(self, game, obs, legal):
        return predict(self.model, game, obs, legal, self.device, rollout=self.rollout)


def recorded(policy, path, revision):
    with gzip.open(path, "rb") as source:
        header, initial = orjson.loads(next(source)), orjson.loads(next(source))
        if header["schema"] not in TRAINING_REPLAY_SCHEMAS:
            raise ValueError(f"Expected a teacher or policy replay in schemas {TRAINING_REPLAY_SCHEMAS}")
        game = policy.episode(initial)
        for before, step in decision_steps(source, initial):
            if step["type"] == "end":
                break
            if before["revision"] == revision:
                command, value = policy.decide(game, before, step["legal"])
                print(orjson.dumps(dict(seed=header["seed"], revision=revision, predicted=command,
                                        recorded=step["action"], exact=command == policy_command(before, step["action"], game),
                                        value=value, modelSha256=policy.sha)).decode())
                return
    raise ValueError(f"Decision at revision {revision} missing from {path}")


def evaluate(policy, cache):
    from train import DEFAULT_BATCH_SIZE, run_epoch
    manifest = orjson.loads((cache / "manifest.json").read_bytes())
    if (manifest["schema"] != CACHE_SCHEMA or not compatible_encoder(manifest.get("encoderSha256")) or
            any(manifest.get(k) != policy.identity.get(k) for k in ("vocab", "catalog", "inputLayout", "trainingRewardVersion"))):
        raise ValueError("Development cache and checkpoint inputs are incompatible")
    torch.set_float32_matmul_precision("high")
    metrics = run_epoch(policy.model, cache, "dev", manifest["steps"]["dev"], policy.device, DEFAULT_BATCH_SIZE, 0)
    print(orjson.dumps(dict(modelSha256=policy.sha, decoderVersion=policy.identity["format"],
                            indexSha256=manifest["indexSha256"], splitSeed=manifest["splitSeed"], dev=metrics)).decode())


def receive(stream):
    header = stream.read(4)
    if not header:
        return None
    if len(header) != 4:
        raise EOFError("Incomplete policy frame header")
    size = struct.unpack("!I", header)[0]
    if not 1 < size <= 16 * 1024 * 1024:
        raise ValueError("Unexpected policy frame size")
    data = stream.read(size)
    if len(data) != size:
        raise EOFError("Incomplete policy request")
    return orjson.loads(data)


def send(connection, payload):
    data = orjson.dumps(payload)
    connection.sendall(struct.pack("!I", len(data)) + data)


def serve(policy, connection, side, opponent=None, *, on_begin=None, policy_lock=None):
    connection.settimeout(90)
    handshake = dict(type="ready", modelSha256=policy.sha)
    if opponent is not None:
        handshake["opponentSha256"] = opponent.sha
    with connection.makefile("rb") as stream:
        hello = receive(stream)
        protocol = 2 if opponent is not None else 1
        if not isinstance(hello, dict) or (hello.get("type"), hello.get("protocol"), hello.get("schema")) != (
                "hello", protocol, LIVE_SCHEMA):
            raise ValueError(f"Rebuild the point simulator for skill aim points (schema {LIVE_SCHEMA})")
        send(connection, handshake)
        return serve_games(policy, opponent, connection, stream, side, on_begin=on_begin, policy_lock=policy_lock)


def serve_games(policy, opponent, connection, stream, side, *, assigned_seed=None, on_begin=None, policy_lock=None):
    players = {side: policy}
    if opponent is not None:
        players[1-side] = opponent
    inputs, seed, game, revision = {}, None, None, -1
    guard = policy_lock if policy_lock is not None else nullcontext()

    def request_skill_points(unit, mode, source):
        selection = dict(seed=seed, revision=revision, unit=unit, mode=mode, source=source)
        send(connection, dict(type="skillSource", **selection))
        reply = receive(stream)
        if (not isinstance(reply, dict) or reply.get("type") != "skillDestinations" or
                any(reply.get(k) != v for k, v in selection.items()) or not reply.get("points")):
            raise ValueError("Skill destinations do not match the selected first point")
        return reply["points"]

    while (msg := receive(stream)) is not None:
        if msg["type"] == "begin":
            seed, initial = msg["seed"], msg["initial"]
            if msg["side"] != side or seed in inputs or (assigned_seed is not None and seed != assigned_seed):
                raise ValueError("Unexpected or repeated game")
            if on_begin:
                on_begin()
            game = None
            with guard:
                for p, controller in players.items():
                    game = controller.begin(initial, seed, p, game)
            if isinstance(game, Episode):
                game.request_skill_points = request_skill_points
            revision = -1
            inputs[seed] = [0, 0]
            send(connection, dict(type="ok", seed=seed))
        elif msg["type"] == "decide":
            obs = msg["observation"]
            actor = obs["player"]
            if (game is None or actor not in players or seed != msg["seed"] or
                    msg["revision"] != obs["revision"] or obs["revision"] <= revision):
                raise ValueError("Unexpected policy side, seed or revision")
            revision = obs["revision"]
            with guard:
                action, _ = players[actor].decide(game, obs, msg["legal"])
            inputs[seed][actor] += 1
            send(connection, dict(type="command", seed=seed, revision=revision, action=action))
        elif msg["type"] == "published" and assigned_seed is not None:
            if seed != assigned_seed or msg["seed"] != seed or msg["side"] != side:
                raise ValueError("Simulator published a different episode")
            return inputs
        else:
            raise ValueError(f"Unexpected request {msg['type']}")
    if assigned_seed is not None:
        raise EOFError(f"Simulator disconnected before publishing seed {assigned_seed}, side {side}")
    return inputs


def run_player(policy, player, folder, side, seed, games, opponent=None, *, mirror_opening=False, on_progress=None,
               log_path=None, policy_lock=None):
    log_path = log_path or folder / "player.log"
    completed = 0
    def report_published_games():
        nonlocal completed
        # The Player publishes the previous replay before sending the next begin request.
        while completed < games and (folder / f"episode-{seed + completed}.jsonl.gz").is_file():
            completed += 1
            on_progress(completed)

    options = ["--episodes", str(games), "--seed", str(seed), "--output", str(folder), "--policy-side", str(side)]
    if opponent is not None:
        options.extend(["--policy-both", "1"])
    if mirror_opening:
        options.extend(["--mirror-opening", "1"])
    with player_connection(player, log_path, options) as connection:
        decisions = serve(policy, connection, side, opponent, policy_lock=policy_lock,
                          on_begin=report_published_games if on_progress else None)
    if on_progress:
        report_published_games()
    return decisions


@contextmanager
def player_connection(player, log_path, options):
    """Own one local Player and its policy socket, including cleanup on failed startup or inference."""
    with socket.socket(socket.AF_INET, socket.SOCK_STREAM) as server:
        server.bind(("127.0.0.1", 0))
        server.listen(1)
        server.settimeout(1)
        args = [str(player), "-batchmode", "-nographics", "-job-worker-count", "1", "-logFile", str(log_path),
                "--zone-size", "7", "--protected-rounds", "3", "--policy-port", str(server.getsockname()[1]), *options]
        proc = subprocess.Popen(args, cwd=player.parent, creationflags=subprocess.CREATE_NO_WINDOW)
        try:
            deadline = time.monotonic() + 90
            while time.monotonic() < deadline and proc.poll() is None:
                try:
                    connection, _ = server.accept()
                    break
                except socket.timeout:
                    continue
            else:
                raise RuntimeError(f"Simulator did not connect, see {log_path}")
            server.close()
            with connection:
                connection.settimeout(90)
                yield connection
            if proc.wait(timeout=45) != 0:
                raise RuntimeError(f"Simulator failed, see {log_path}")
        finally:
            if proc.poll() is None:
                proc.kill()
                proc.wait()


def run_side(policy, player, folder, side, seed, games, opponent=None, *, mirror_opening=False, on_progress=None,
             log_path=None):
    decisions = run_player(policy, player, folder, side, seed, games, opponent,
                           mirror_opening=mirror_opening, on_progress=on_progress, log_path=log_path)
    matches = []
    for game_seed in range(seed, seed + games):
        path = folder / f"episode-{game_seed}.jsonl.gz"
        with gzip.open(path, "rb") as trace:
            header, initial = orjson.loads(next(trace)), orjson.loads(next(trace))
            opening = hashlib.sha256(orjson.dumps(initial, option=orjson.OPT_SORT_KEYS)).hexdigest()
            end = None
            actions = [0, 0]
            for raw in trace:
                row = orjson.loads(raw)
                if row["type"] == "step":
                    actions[row["player"]] += 1
                elif row["type"] == "end":
                    end = row
        provenance = dict(side=side, modelSha256=policy.sha)
        if opponent is not None:
            provenance["opponentSha256"] = opponent.sha
        if (header["policy"] != provenance or header.get("mirroredOpening", False) != mirror_opening or
                end is None or end["status"] not in ("completed", "truncated") or
                actions[side] != decisions[game_seed][side] or
                (end["status"] == "completed" and actions[side] < 1) or
                (opponent is not None and actions != decisions[game_seed])):
            raise ValueError(f"Policy provenance or decision count mismatch in {path}")
        matches.append(dict(seed=game_seed, side=side, first=initial["first"], orientation=initial["orientation"],
                            openingSha256=opening, build=header["build"], status=end["status"],
                            winner=end["winner"], reason=end["reason"], rounds=end["roundsStarted"],
                            actions=end["actions"], modelActions=actions[side], rewards=end["rewards"]))
    return matches


def play_pairs(policy, player, folder, seed, pairs, opponent=None, *, mirror_opening=False, before_verify=None,
               on_progress=None, batch_metrics=None):
    folder, player = folder.resolve(), player.resolve(strict=True)
    if pairs < 1 or not 0 <= seed <= 2**31 - pairs:
        raise ValueError("Invalid game seed range")
    folder.mkdir(parents=True, exist_ok=True)
    if any(folder.iterdir()):
        raise FileExistsError("Use an empty match directory")
    matches = run_batched_pairs(policy, opponent, player, folder, seed, pairs, run_side=run_side,
                                mirror_opening=mirror_opening, on_progress=on_progress, metrics=batch_metrics)
    return finish_pairs(folder, matches, seed, pairs, policy.sha, opponent.sha if opponent else None,
                        mirror_opening=mirror_opening, before_verify=before_verify)


def finish_pairs(folder, matches, seed, pairs, model_sha, opponent_sha, *, mirror_opening=False, verify=True,
                 before_verify=None):
    # Keep the PPO sample order independent of which simulator finished first.
    matches.sort(key=lambda match: (match["side"], match["seed"]))
    expected = ((side, value) for side in (0, 1) for value in range(seed, seed + pairs))
    for match, key in zip(matches, expected, strict=True):
        if (match["side"], match["seed"]) != key:
            raise ValueError("Missing, repeated or unexpected paired game")
    for a, b in zip(matches[:pairs], matches[pairs:], strict=True):
        if a["openingSha256"] != b["openingSha256"] or a["build"] != b["build"]:
            raise ValueError("Paired openings or game versions differ")
    if verify:
        if before_verify:
            before_verify()
        verify_matches(folder, matches)
    summary = dict(modelSha256=model_sha, trainingRewardVersion=REWARD_VERSION, matches=matches)
    if mirror_opening:
        summary["mirroredOpening"] = True
    if opponent_sha is not None:
        summary["opponentSha256"] = opponent_sha
    atomic_json(folder / "matches.json", summary)
    return matches


def match_statistics(matches):
    completed = [match for match in matches if match["status"] == "completed"]
    wins = sum(match["winner"] == match["side"] for match in completed)
    losses = sum(match["winner"] == 1 - match["side"] for match in completed)
    scores = [match["rewards"][match["side"]] for match in completed if match["rewards"] is not None]
    return dict(games=len(matches), completed=len(completed), wins=wins, losses=losses,
                draws=len(completed)-wins-losses, truncated=len(matches)-len(completed),
                winRate=wins/len(completed) if completed else None,
                meanRounds=sum(match["rounds"] for match in matches)/len(matches) if matches else None,
                meanScore=sum(scores)/len(scores) if scores else None)


def main(argv=None, report=None):
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("checkpoint", type=Path)
    cli.add_argument("--device", help="Override inference device (play automatically uses CUDA when available)")
    command = cli.add_subparsers(dest="mode", required=True)
    replay = command.add_parser("predict", help="Predict a single recorded decision")
    replay.add_argument("episode", type=Path)
    replay.add_argument("--revision", type=int, required=True)
    dev = command.add_parser("evaluate", help="Measure complete commands and conditional stages on a development split")
    dev.add_argument("cache", type=Path)
    play = command.add_parser("play", help="Swap sides on fresh openings against unit trees or a frozen model")
    play.add_argument("player", type=Path)
    play.add_argument("output", type=Path)
    play.add_argument("--seed", type=int, required=True)
    play.add_argument("--pairs", type=int, default=3)
    play.add_argument("--mirror-opening", action="store_true", help="Give both sides identical units on mirrored cells and terrain")
    play.add_argument("--opponent", type=Path, help="Checkpoint for the opposite side (default: unit trees)")
    play.add_argument("--discard-replays", action="store_true", help="Keep evaluation results and discard raw replay files")
    args = cli.parse_args(argv)
    device = args.device or ("cuda" if args.mode == "play" and torch.cuda.is_available() else "cpu")
    policy = Policy(args.checkpoint, device)
    if args.mode == "predict":
        recorded(policy, args.episode, args.revision)
    elif args.mode == "evaluate":
        evaluate(policy, args.cache)
    else:
        opponent = None
        if args.opponent is not None:
            opponent = policy if args.opponent.resolve() == args.checkpoint.resolve() else Policy(args.opponent, device)
        batch_metrics = {}
        total = 2 * args.pairs
        def progress(done):
            report("evaluating", workDone=done, workTotal=total)
        if report:
            progress(0)
        matches = play_pairs(policy, args.player, args.output, args.seed, args.pairs, opponent,
                             mirror_opening=args.mirror_opening, on_progress=progress if report else None,
                             batch_metrics=batch_metrics,
                             before_verify=(lambda: report("evaluation-verifying")) if report else None)
        stats = match_statistics(matches)
        stats.update(batch_metrics)
        atomic_json(args.output / "evaluation.json", dict(stats, seed=args.seed, pairs=args.pairs,
                    modelSha256=policy.sha, opponentSha256=opponent.sha if opponent else None,
                    mirrorOpening=args.mirror_opening))
        if args.discard_replays:
            from replay import discard_match_replays
            discard_match_replays(args.output)
        print("Evaluation", orjson.dumps(stats).decode(), flush=True)
        if report:
            report("evaluation-saved", **stats)
    return "finished"


if __name__ == "__main__":
    main()
