using System;
using BbxCommon;
using UnityEngine;
using Cues = HighLevelWar.CrownHitPresentationOptions;

namespace HighLevelWar
{
    public sealed partial class CrownBoardController
    {
        private enum Blessing { Focus, Sprout, Dial, Echo, Spring, Return, Shield, Seal, Gather, Trail, Scatter }
        private const Cues BlessingHits = Cues.Spring | Cues.SharedDew | Cues.GrantWard |
            Cues.WardSaved | Cues.FatiguingHit | Cues.MagicSealed;
        private Material blessingSurface;

        private void DrawBlessing(ref int count, Blessing layer, Vector2 center, Vector2 size, float phase,
            float variant = 0, float opacity = 1, float angle = 0, Sprite frame = null)
        {
            if (phase <= 0 || phase >= 1) return;
            if (blessingSurface == null)
                blessingSurface = Array.Find(ResourceApi.LoadNativeMaterials("Crown/Art/Effects"),
                    m => m.name == "Crown_MusaBlessingSurface") ?? throw new InvalidOperationException("Missing Musa blessing surface");
            float visibility = Mathf.Lerp(.35f, 1, CrownPreferences.Current.Flash);
            var parameters = new Vector4((int)layer, phase, variant, opacity * visibility);
            int order = layer == Blessing.Echo ? CrownSpriteOrder.Ghost : CrownSpriteOrder.Foreground + 1;
            AreaItem(count++).Surface(blessingSurface, center, size, angle, parameters, spellFrame: frame, sortOrder: order);
        }

        private void RenderBlessings(CrownBattleEvent hit, CrownMapDefinition map, ref int count)
        {
            float time = component.PresentationTime;
            var flags = hit.HitPresentation;
            if ((flags & (Cues.DewBlessing | Cues.Foresight)) != 0)
            {
                var caster = UnitDrawing(hit.Actor);
                if (caster == null || !caster.HasDrawnUnit || !component.Animations.PrepareCurrent(component, hit)) return;
                CrownUnitState actor = null;
                foreach (var u in component.VisualUnits)
                    if (u.Id == hit.Actor) { actor = u; break; }
                if (actor == null) return;
                var clip = component.Animations.Event(component, hit.SubjectId, CrownBoardRules.UnitData(actor).VisualId, hit);
                var pose = clip.Frames[CrownPresentation.SkillAnimationFrame(clip, time)];
                var point = caster.SpellFramePoint(Sprite(pose.SpriteKey), pose,
                    CrownPresentation.FacesLeft(component, hit.Actor), clip);
                bool foresight = (flags & Cues.Foresight) != 0;
                float t = Mathf.Clamp01(time / clip.Duration);
                DrawBlessing(ref count, Blessing.Focus, point, Vector2.one * 31, t / .82f, foresight ? 1 : 0);
                if (!foresight)
                {
                    // Keep the stem rooted just below the center of the selected tile.
                    DrawBlessing(ref count, Blessing.Sprout, MapPoint(hit.AimCell, map) + Vector2.up * 14,
                        Vector2.one * 108, t);
                    return;
                }
                var ally = UnitDrawing(hit.Target);
                if (ally == null || !ally.HasDrawnUnit || !ally.DewAnchors(out var head, out var foot)) return;
                DrawBlessing(ref count, Blessing.Dial, foot, new Vector2(63, 32), t);
                if (ally.SpellBodySurface(out var sprite, out var rect, out bool left))
                {
                    float offset = (1 - t) * (1 - t) * (left ? 1 : -1);
                    for (int i = 1; i <= 2; ++i)
                        DrawBlessing(ref count, Blessing.Echo, rect.center + Vector2.right * (offset * i * 16),
                            rect.size / 1.6f, t, left ? -1 : 1, .44f / i, frame: sprite);
                }
                if ((flags & Cues.ForesightShield) != 0)
                    DrawBlessing(ref count, Blessing.Shield, Vector2.Lerp(foot, head, .55f), Vector2.one * 40, (t - .38f) / .62f);
                return;
            }

            // Chained hits share one playback cursor but each hop has its own flight and target.
            if (component.ScatterEventIndices.Count > 1)
            {
                for (int i = 0; i < component.ScatterEventIndices.Count; ++i)
                {
                    var entry = component.PresentationEvents[component.ScatterEventIndices[i]];
                    if (CrownAttackCsvData.HasCue(entry.AttackId,CrownAttackCsvData.Cue.Sand))
                        RenderSandFlight(entry, component.ScatterProjectiles[i], map, time, ref count);
                    if ((entry.HitPresentation & BlessingHits) != 0 || CrownAttackCsvData.HasCue(entry.AttackId,CrownAttackCsvData.Cue.Sand))
                        RenderBlessingHit(entry, time - CrownPresentation.ScatterImpactAt(component, i), ref count);
                }
                return;
            }
            if (CrownAttackCsvData.HasCue(hit.AttackId,CrownAttackCsvData.Cue.Sand))
                RenderSandFlight(hit, component.Projectile, map, time, ref count);
            if ((flags & BlessingHits) == 0 && !CrownAttackCsvData.HasCue(hit.AttackId,CrownAttackCsvData.Cue.Sand) && hit.AreaResultCount == 0 && hit.Area == null) return;
            float age = time - CrownPresentation.ImpactAt(component, hit);
            if (age < 0) return;
            RenderBlessingHit(hit, age, ref count);
            for (int i = component.PresentationIndex + 1, end = CrownPresentation.AreaBatchEnd(component, hit); i < end; ++i)
                RenderBlessingHit(component.PresentationEvents[i], age, ref count);
        }

        private void RenderSandFlight(CrownBattleEvent hit, CrownProjectileFlight bolt, CrownMapDefinition map, float time, ref int count)
        {
            if (!bolt.HasProjectile || UnitDrawing(hit.Actor)?.HasDrawnUnit != true) return;
            var origin = MapPoint(new CrownCell(0, 0), map);
            // Sand launches at contact on frame zero. Keep the burst on the staff for the charge span.
            float gatherSeconds = Mathf.Max(bolt.TravelStart, bolt.SurfaceDefinition?.SurfaceCharge ?? 0);
            if (hit.ChainIndex <= 1 && gatherSeconds > 0)
                DrawBlessing(ref count, Blessing.Gather, origin + bolt.Start * 48, Vector2.one * 31, time / gatherSeconds);
            if (!bolt.Visible) return;
            float phase = (time - bolt.TravelStart) / Mathf.Max(.001f, bolt.FlightSeconds);
            var center = origin + bolt.Position * 48 - bolt.Tangent.normalized * 11;
            DrawBlessing(ref count, Blessing.Trail, center, new Vector2(30, 17), phase, angle: bolt.RotationAt(time));
        }

        private void RenderBlessingHit(CrownBattleEvent hit, float age, ref int count)
        {
            if (age < 0) return;
            var flags = hit.HitPresentation;
            if ((flags & BlessingHits) == 0 && !CrownAttackCsvData.HasCue(hit.AttackId,CrownAttackCsvData.Cue.Sand)) return;
            var target = UnitDrawing(hit.Target);
            if (target == null || !target.HasDrawnUnit || !target.DewAnchors(out var head, out var foot)) return;
            var center = Vector2.Lerp(foot, head, .55f);
            if (CrownAttackCsvData.HasCue(hit.AttackId,CrownAttackCsvData.Cue.Sand))
                DrawBlessing(ref count, Blessing.Scatter, center, Vector2.one * 41, age / .34f);
            if ((flags & Cues.Spring) != 0)
                DrawBlessing(ref count, Blessing.Spring, center, new Vector2(40, Mathf.Max(42, head.y - foot.y + 18)), age / .84f);
            if ((flags & Cues.SharedDew) != 0)
                DrawBlessing(ref count, Blessing.Return, center, Vector2.one * 74, age / .68f);
            if ((flags & Cues.GrantWard) != 0)
                DrawBlessing(ref count, Blessing.Seal, head + Vector2.up * 7, Vector2.one * 26, (age - .28f) / .76f);
            if ((flags & (Cues.WardSaved | Cues.MagicSealed | Cues.FatiguingHit)) != 0)
            {
                int mark = (flags & Cues.WardSaved) != 0 ? 0 : (flags & Cues.MagicSealed) != 0 ? 1 : 2;
                DrawBlessing(ref count, Blessing.Seal, center, Vector2.one * 47, age / .53f, mark);
            }
        }

        // The combat cursor is reset per event. Muted or skipped tracks must not replay a cue.
        private void BlessingSound(uint cue, string key, float volume)
        {
            if (component.PresentationBlocked || (CombatCursor.SpellReleaseCues & cue) != 0) return;
            CombatCursor.SpellReleaseCues |= cue;
            PlayAnimationAudio(key, volume);
        }

        private void PlayBlessingImpact(Cues flags)
        {
            if ((flags & Cues.WardSaved) != 0) BlessingSound(1u << 24, "Crown_Musa_Ward", .64f);
            else if ((flags & Cues.MagicSealed) != 0) BlessingSound(1u << 24, "Crown_Musa_SealChime", .56f);
            else if ((flags & Cues.FatiguingHit) != 0) BlessingSound(1u << 24, "Crown_Musa_Strike", .54f);
            if ((flags & Cues.SharedDew) != 0) BlessingSound(1u << 25, "Crown_Musa_Return", .41f);
        }
    }
}
