# W-08 death regression

Formal GameStageEntryLauncher CrownMenuStageEntry -> EnterBattleStageGroup forest-ridges seed20261128, bothLocal, no default units, Fog=false.

[{"Id":1,"UnitId":"Northern_OrthodoxPriest","Owner":0,"X":6,"Y":6,"Hp":30,"Sp":20},{"Id":2,"UnitId":"Northern_OrthodoxPriest","Owner":0,"X":7,"Y":6,"Hp":30,"Sp":20},{"Id":3,"UnitId":"Northern_WarriorMonk","Owner":0,"X":6,"Y":7,"Hp":40,"Sp":0},{"Id":4,"UnitId":"Empire_RobinHood","Owner":1,"X":8,"Y":6,"Hp":35,"Sp":20},{"Id":5,"UnitId":"Empire_PeasantLevy","Owner":1,"X":9,"Y":7,"Hp":18,"Sp":20}]

W-DEATH / PRAYER target-death PASS: target3 winter dies; Died1/Removed1/death-event1; silent hit shield6/temp4; surviving caster cancels/refunds20; no counter/heal; hero4 XP 0->14 expected+14.

Death XP uniqueness PASS: next real Northern+Empire turn cycle leaves hero XP unchanged; notifications remain Died1/Removed1; no repeated death event.

PRAYER-CASTER-DEATH/FUNC-05 winter regression PASS: caster2 died through real winter EndTurn; no usable refund, no later heal, graph removed. Live winter feedback=True flash=False.

W-SNAPSHOT PASS: actual non-Northern EndTurn; fixture Died listener for first2HP target transfers V1 using public Set+FlushDirty, target2 territory0->1 before its damage; target2 still gets exactly one2HP hit from the batch's initial snapshot. Listener is test input only and removed in finally; no gameplay rule changed.

Ordinary damage regression PASS: queued priest attack after silent winter; 2 damaging attack/counter journals SuppressHitReaction=false; actual target hit pose/flash observed.

Area default functional regression PASS: direct production ApplyAreaDamage(creator4,owner1,target2,2,null) after silent damage retains SuppressHitReaction=false; shield6->4, HP unchanged. This checks default/commit entry, not a complete area skill or area animation.

Auto-end PASS: Empire Surrender retires seat1, automatically ends once, two Northern victims each2HP, CurrentPlayer2, no premature winner.

Retired-seat PASS: Republic2->Northern3->Northern0->Republic2 skips seat1; Northern endings emit no winter.

Auto-end victory PASS: explicit2HP Northern0 victim dies during Republic2 surrender's winter batch; winner3 settles before NextPlayer/BeginTurn, Northern3 own-turn unchanged; target1 damage occurs once.