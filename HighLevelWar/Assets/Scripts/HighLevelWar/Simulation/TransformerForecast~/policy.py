"""Select a unit on the shared board, then score releases from that unit's local observations."""

import math

import numpy as np
import torch
from torch import nn
from torch.nn import functional as F

from encoding import FEATURES, FORECAST_FIELDS, KINDS, RADIUS, model_decision

DECODERS = {"joint": 1, "staged": 2}
MASKED_SCORE = -1e9


def action_log_probs(scores, noise):
    logp = F.log_softmax(scores, -1)
    if noise == 0:
        return logp
    valid = scores.ne(MASKED_SCORE)
    count = valid.sum(dim=-1, keepdim=True).clamp_min(1)
    uniform = (math.log(noise) - count.to(logp.dtype).log()).expand_as(logp)
    return torch.logaddexp(logp + math.log1p(-noise), uniform.masked_fill(~valid, MASKED_SCORE))


def padded(samples, key, device, dtype):
    arrays = [s[key] for s in samples]
    shape = (len(arrays), max(map(len, arrays)), *arrays[0].shape[1:])
    data = np.zeros(shape, arrays[0].dtype)
    for i, array in enumerate(arrays):
        data[i, : len(array)] = array
    return torch.as_tensor(data, device=device, dtype=dtype)


def selection_batch(samples, device):
    actors = padded(samples, "actors", device, torch.long)
    counts = torch.as_tensor([len(s["actors"]) for s in samples], device=device)
    return dict(
        board=padded(samples, "board", device, torch.long),
        board_features=padded(samples, "board_features", device, torch.float32),
        actor_rows=actors[:, :, 0],
        selectable=actors[:, :, 1].bool(),
        present=torch.arange(actors.size(1), device=device)[None, :] < counts[:, None],
    )


def local_batch(samples, device):
    choices = padded(samples, "choices", device, torch.long)
    counts = torch.as_tensor([len(s["choices"]) for s in samples], device=device)
    return dict(
        tokens=padded(samples, "tokens", device, torch.long),
        features=padded(samples, "features", device, torch.float32),
        query=torch.as_tensor([s["query"] for s in samples], dtype=torch.long, device=device),
        choices=choices,
        effects=padded(samples, "effects", device, torch.long),
        effect_features=padded(samples, "effect_features", device, torch.float32),
        geometry=padded(samples, "geometry", device, torch.float32),
        valid=torch.arange(choices.size(1), device=device)[None, :] < counts[:, None],
        groups=1 + max(int(s["choices"][:, 1].max()) for s in samples),
    )


def collate(samples, device):
    batch = {
        **selection_batch(samples, device),
        **local_batch(samples, device),
        "label": torch.as_tensor([s["label"] for s in samples], dtype=torch.long, device=device),
        "value": torch.as_tensor([s["value"] for s in samples], dtype=torch.float32, device=device),
    }
    continued = [i for i, s in enumerate(samples) if s.get("next_label", -1) >= 0]
    if continued:
        rows = torch.as_tensor(continued, device=device)
        starts = torch.as_tensor([s.get("next_start", len(s["choices"])) for s in samples], device=device)
        primary = torch.arange(batch["valid"].size(1), device=device)[None, :] < starts[:, None]
        batch.update(primary=batch["valid"] & primary, next_rows=rows, next_valid=(batch["valid"] & ~primary)[rows],
                     next_labels=torch.as_tensor([samples[i]["next_label"] for i in continued], device=device))
    return batch


def actions_at_cell(actions, cells, destination):
    return actions.masked_fill(cells != destination[:, None], MASKED_SCORE)


def pick_command(actions, destinations, cells):
    return actions_at_cell(actions, cells, destinations.argmax(1)).argmax(1)


class PointPolicy(nn.Module):
    def __init__(self, vocab_size, width=128, heads=4, layers=4, decoder_version=2):
        super().__init__()
        if decoder_version not in DECODERS.values():
            raise ValueError(f"Unsupported point decoder version {decoder_version}")
        if layers < 1:
            raise ValueError("Unit selection requires at least one attention layer")
        self.decoder_version = decoder_version
        hidden = 48
        self.names = nn.Embedding(vocab_size, width, padding_idx=0)
        self.end_query = nn.Parameter(torch.zeros(width))
        self.features = nn.Linear(FEATURES, width)
        self.offset = nn.Linear(2, width, bias=False)
        self.parent = nn.Linear(width, width, bias=False)
        self.layers = nn.ModuleList(
            nn.TransformerEncoderLayer(
                width,
                heads,
                dim_feedforward=2 * width,
                dropout=0,
                batch_first=True,
                norm_first=True,
                activation="gelu",
            )
            for _ in range(layers)
        )
        self.norm = nn.LayerNorm(width)
        self.actor = nn.Sequential(nn.Linear(width, hidden), nn.GELU(), nn.Linear(hidden, 1))
        self.state_value = nn.Sequential(nn.Linear(width, hidden), nn.GELU(), nn.Linear(hidden, 1))
        self.actor_choice = nn.Linear(width, hidden)
        self.mode_choice = nn.Linear(width, hidden)
        self.target_choice = nn.Linear(width, hidden)
        self.landing_choice = nn.Linear(width, hidden)
        self.choice_kind = nn.Embedding(len(KINDS), hidden)
        self.geometry = nn.Linear(8, hidden)
        self.forecast = nn.Linear(FORECAST_FIELDS, hidden)
        self.forecast_out = nn.Linear(hidden, hidden, bias=False)
        self.command = nn.Sequential(nn.GELU(), nn.Linear(hidden, hidden), nn.GELU(), nn.Linear(hidden, 1))
        if decoder_version == DECODERS["staged"]:
            self.opportunity = nn.Sequential(nn.GELU(), nn.Linear(hidden, 16), nn.ReLU())
            self.destination = nn.Sequential(nn.Linear(16, hidden), nn.GELU(), nn.Linear(hidden, 1))

    def embed_rows(self, tokens, features):
        return self.names(tokens[..., 0]) + self.features(features) + self.offset(tokens[..., 2:4].float() / RADIUS)

    def memory(self, tokens, features):
        ids, parents = tokens[:, :, 0], tokens[:, :, 1]
        rows = torch.arange(len(tokens), device=tokens.device)[:, None]
        base = self.embed_rows(tokens, features)
        memory = base + self.parent(base[rows, parents.clamp_min(0)].masked_fill(parents.lt(0).unsqueeze(-1), 0))
        return memory, ids.eq(0)

    def attend(self, query, memory, padding, layers, projected=None):
        allowed = (~padding)[:, None, None, :] if projected is not None else None
        for index, layer in enumerate(layers):
            normalized = layer.norm1(query)
            if projected is None:
                keys = layer.norm1(memory)
                attention = layer.self_attn(normalized, keys, keys, key_padding_mask=padding, need_weights=False)[0]
            else:
                width = query.size(-1)
                attn = layer.self_attn
                q = F.linear(normalized, attn.in_proj_weight[:width], attn.in_proj_bias[:width])
                k, v = projected[2 * index], projected[2 * index + 1]
                q, k, v = (x.unflatten(-1, (attn.num_heads, attn.head_dim)).transpose(1, 2) for x in (q, k, v))
                context = F.scaled_dot_product_attention(q, k, v, attn_mask=allowed)
                attention = attn.out_proj(context.transpose(1, 2).flatten(2))
            query = query + attention
            query = query + layer.linear2(layer.activation(layer.linear1(layer.norm2(query))))
        return self.norm(query)

    def select_units(self, batch, *, encoded=None):
        projected = None
        if encoded is None:
            memory, padding = self.memory(batch["board"], batch["board_features"])
        else:
            memory, padding, projected = encoded
        indices = batch["actor_rows"]
        rows = torch.arange(len(indices), device=indices.device)[:, None]
        query = torch.where(indices.lt(0).unsqueeze(-1), self.end_query, memory[rows, indices.clamp_min(0)])
        # All candidate queries share one pass over the same terrain and unit records.
        contexts = self.attend(query, memory, padding, (self.layers[0],), projected)
        actors = self.actor(contexts).squeeze(-1).float().masked_fill(~batch["selectable"], MASKED_SCORE)
        real = batch["present"].clone()
        real[:, 0] = ~real[:, 1:].any(1)
        pooled = (contexts * real.unsqueeze(-1)).sum(1) / real.sum(1, keepdim=True)
        return actors, self.state_value(pooled).squeeze(-1).float()

    def score_releases(self, batch, *, encoded=None):
        projected = None
        if encoded is None:
            memory, padding = self.memory(batch["tokens"], batch["features"])
        else:
            memory, padding, projected = encoded
        rows = torch.arange(len(memory), device=memory.device)[:, None]
        query = memory[rows, batch["query"][:, None]]
        local = self.attend(query, memory, padding, self.layers, projected)
        _, _, kinds, modes, targets, places = batch["choices"].unbind(-1)

        def feature(head, indices):
            return head(memory[rows, indices.clamp_min(0)]).masked_fill(indices.lt(0).unsqueeze(-1), 0)

        combined = (
            self.actor_choice(local)
            + feature(self.mode_choice, modes)
            + feature(self.target_choice, targets)
            + feature(self.landing_choice, places)
            + self.choice_kind(kinds)
            + self.geometry(batch["geometry"])
        )
        # Each row is bound to a specific command, attack mode and victim, including area attacks.
        command, attack, victim = batch["effects"].unbind(-1)
        outcomes = batch["effect_features"]
        prediction = self.forecast(outcomes) + feature(self.mode_choice, attack) + feature(self.target_choice, victim)
        impact = self.forecast_out(F.gelu(prediction)) * outcomes[:, :, -1:]
        combined = combined.scatter_add(1, command.unsqueeze(-1).expand_as(impact), impact.to(combined.dtype))
        options = self.command(combined).squeeze(-1).float().masked_fill(~batch["valid"], MASKED_SCORE)
        opportunities = self.opportunity(combined).float() if self.decoder_version == DECODERS["staged"] else None
        return options, opportunities

    def forward(self, batch):
        actors, value = self.select_units(batch)
        options, opportunities = self.score_releases(batch)
        return actors, options, value, opportunities

    def unit_scores(self, batch, options, opportunities, unit):
        actors, groups = batch["choices"][:, :, 0], batch["choices"][:, :, 1]
        allowed = batch.get("primary", batch["valid"]) & (actors == unit[:, None])
        actions = options.masked_fill(~allowed, MASKED_SCORE)
        shape = (len(unit), batch["groups"])
        if opportunities is None:
            places = options.new_full(shape, MASKED_SCORE)
            return actions, places.scatter_reduce_(1, groups, actions, reduce="amax")
        counts = groups.new_zeros(shape).scatter_add_(1, groups, allowed.long())
        features = opportunities.masked_fill(~allowed.unsqueeze(-1), 0.0)
        pooled = features.new_zeros((*shape, features.size(-1)))
        pooled.scatter_reduce_(1, groups.unsqueeze(-1).expand_as(features), features, reduce="amax")
        return actions, self.destination(pooled).squeeze(-1).float().masked_fill(counts == 0, MASKED_SCORE)

    def policy_logprob(self, batch, action_noise=0.0):
        actors, options, values, opportunities = self(batch)
        rows = torch.arange(len(values), device=values.device)
        label = batch["label"]
        chosen = batch["choices"][rows, label]
        actions, places = self.unit_scores(batch, options, opportunities, chosen[:, 0])
        at_landing = actions_at_cell(actions, batch["choices"][:, :, 1], chosen[:, 1])
        logp = (
            action_log_probs(actors, action_noise)[rows, chosen[:, 0]]
            + action_log_probs(places, action_noise)[rows, chosen[:, 1]]
            + action_log_probs(at_landing, action_noise)[rows, label]
        )
        if "next_rows" in batch:
            rows = batch["next_rows"]
            scores = options[rows].masked_fill(~batch["next_valid"], MASKED_SCORE)
            extra = action_log_probs(scores, action_noise).gather(1, batch["next_labels"][:, None])
            logp = logp.index_add(0, rows, extra[:, 0])
        return logp, values

    def objective(self, batch):
        actors, options, value, opportunities = self(batch)
        choices, labels = batch["choices"], batch["label"]
        rows = torch.arange(len(labels), device=labels.device)
        target = choices[rows, labels]
        cells = choices[:, :, 1]
        teacher_unit, teacher_cell = target[:, 0], target[:, 1]
        unit_actions, destinations = self.unit_scores(batch, options, opportunities, teacher_unit)
        cell_actions = actions_at_cell(unit_actions, cells, teacher_cell)
        loss = (
            F.cross_entropy(actors, teacher_unit)
            + F.cross_entropy(destinations, teacher_cell)
            + F.cross_entropy(cell_actions, labels)
            + 0.1 * F.smooth_l1_loss(value, batch["value"])
        )
        if "next_rows" in batch:
            next_rows = batch["next_rows"]
            next_scores = options[next_rows].masked_fill(~batch["next_valid"], MASKED_SCORE)
            loss = loss + F.cross_entropy(next_scores, batch["next_labels"], reduction="sum") / len(labels)
        with torch.no_grad():
            picked_actor = actors.argmax(1)
            picked = pick_command(unit_actions, destinations, cells)
            right_actor = picked_actor == teacher_unit
            exact = right_actor & (picked == labels)
            optional = (batch["selectable"].sum(1) > 1) | (batch["valid"].sum(1) > 1)
            attack, heal, unit = target[:, 2] == 2, target[:, 2] == 3, target[:, 2] != 0
            right_unit = unit & right_actor
            right_cell = right_unit & (cells[rows, picked] == teacher_cell)
            given_unit_cell = unit & (destinations.argmax(1) == teacher_cell)
            given_cell_action = unit & (cell_actions.argmax(1) == labels)
            multiple = unit & (
                batch.get("primary", batch["valid"]) & (choices[:, :, 0] == teacher_unit[:, None]) & (cells == teacher_cell[:, None])
            ).sum(1).gt(1)
            if "next_rows" in batch:
                right_second = next_scores.argmax(1) == batch["next_labels"]
                exact[next_rows] &= right_second
                given_cell_action[next_rows] &= right_second
                multiple[next_rows] |= batch["next_valid"].sum(1) > 1
                optional = (batch["selectable"].sum(1) > 1) | (batch["primary"].sum(1) > 1)
                optional[next_rows] |= batch["next_valid"].sum(1) > 1
            totals = dict(
                loss=loss.detach() * len(labels),
                exact=exact.sum(),
                semantic=exact.sum(),
                actor=right_actor.sum(),
                kind=(right_actor & (choices[rows, picked, 2] == target[:, 2])).sum(),
                discretionary=(exact & optional).sum(),
                choices=optional.sum(),
                attack=(exact & attack).sum(),
                attacks=attack.sum(),
                heal=(exact & heal).sum(),
                heals=heal.sum(),
                error=(value - batch["value"]).abs().sum(),
                units=unit.sum(),
                greedyUnits=right_unit.sum(),
                greedyCells=right_cell.sum(),
                greedyActions=(exact & unit).sum(),
                givenUnitCells=given_unit_cell.sum(),
                givenCellActions=given_cell_action.sum(),
                multiple=multiple.sum(),
                multipleActions=(given_cell_action & multiple).sum(),
            )
        return loss, totals


def choose(scores, generator, noise):
    if generator is None:
        return scores.argmax(1), 0.0
    logp = action_log_probs(scores, noise)
    index = torch.multinomial(logp.exp(), 1, generator=generator)
    return index.squeeze(1), logp.gather(1, index)

def first_command(model, game, obs, legal, device, generator, noise):
    board, ids = game.selection(obs, legal)
    if not board["actors"][:, 1].any():
        raise ValueError("No selectable unit or end turn")
    actors, value = model.select_units(selection_batch([board], device))
    unit, p1 = choose(actors, generator, noise)
    slot = unit.item()
    if ids[slot] == 0:
        return model_decision("EndTurn", 0, 0, 0, None, 0), value.item(), float(p1)
    sample, commands = game.local_options(obs, legal, ids[slot], slot)
    batch = local_batch([sample], device)
    options, opportunities = model.score_releases(batch)
    actions, places = model.unit_scores(batch, options, opportunities, unit)
    cells = batch["choices"][:, :, 1]
    landing, p2 = choose(places, generator, noise)
    selected, p3 = choose(actions_at_cell(actions, cells, landing), generator, noise)
    kind, unit_id, cell, mode, target, landing_cell = commands[selected.item()]
    return model_decision(kind, unit_id, landing_cell, cell, mode, target), value.item(), float(p1 + p2 + p3)

@torch.inference_mode()
def decode_command(model, game, obs, legal, device, generator=None, *, action_noise=0.0, rollout=None):
    if rollout is None:
        command, value, logp = first_command(model, game, obs, legal, device, generator, action_noise)
    else:
        command, value, logp = rollout.decide(game, obs, legal, generator, action_noise)
    release = command["release"]
    if "source" in release:
        unit, mode, source = command["unit"], release["mode"], release["source"]
        points = (game.request_skill_points(unit, mode, source) if game.request_skill_points is not None
                  else game.recorded_destinations(legal, unit, mode, source))
        second = game.destination_options(obs["revision"], unit, mode, source, points)
        if len(points) == 1:
            index, extra = 0, 0.0
        elif rollout is None:
            scores, _ = model.score_releases(local_batch([second], device))
            index, extra = choose(scores, generator, action_noise)
            index, extra = index.item(), float(extra)
        else:
            index, extra = rollout.choose_destination(game, second, generator, action_noise)
        release["cell"] = points[index]
        logp += extra
    return command, value, logp


def predict(model, game, obs, legal, device, *, rollout=None):
    command, value, _ = decode_command(model, game, obs, legal, device, rollout=rollout)
    return command, value
