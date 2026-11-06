# W-06 merged actual flow

Launcher CrownMenuStageEntry -> EnterBattleStageGroup; forest-ridges seed20261116, bothLocal, default units disabled. Units priest6,6 monk7,6 levy9,7. Setup corrected catalog ID and terrain before successful mount. First event archive failed Newtonsoft Vector2 recursive properties after action already committed; scalar-only archive recovered same actual events, no repeated turn.

W-06 Empire EndTurn: PASS, each Northern target loses2HP with suppressed hit reaction
[{"Kind":"疆域伤害","Actor":-1,"Target":1,"HpLoss":2,"ShieldLoss":0,"TemporaryShieldLoss":0,"HpAfter":28,"ShieldAfter":0,"TemporaryShieldAfter":0,"SuppressHitReaction":true,"SubjectId":"CROWN_NORTHERN_WINTER"},{"Kind":"疆域伤害","Actor":-1,"Target":2,"HpLoss":2,"ShieldLoss":0,"TemporaryShieldLoss":0,"HpAfter":38,"ShieldAfter":0,"TemporaryShieldAfter":0,"SuppressHitReaction":true,"SubjectId":"CROWN_NORTHERN_WINTER"}]

PRAYER-CONTROL/FUNC-03 PASS: actual skill command with Destination=target.Cell paid20SP; target ChangeOwner to enemy immediately canceled/refunded20; Acted remains true; transfer back did not resume. Earlier command omitted Destination and was correctly rejected without spending.

W-NORTH/FUNC-02 PASS: real Northern EndTurn emitted0 winter events.

W-DEATH/FUNC-04 and shield regression PASS: actual Empire EndTurn kills2HP target once; hit HPafter0, shield6/temp4 unchanged; one independent death event; no counter; target removed.
[{"Kind":"疆域伤害","Target":1,"Actor":-1,"HpLoss":2,"HpAfter":26,"ShieldAfter":0,"TemporaryShieldAfter":0,"SuppressHitReaction":true},{"Kind":"疆域伤害","Target":2,"Actor":-1,"HpLoss":2,"HpAfter":0,"ShieldAfter":6,"TemporaryShieldAfter":4,"SuppressHitReaction":true},{"Kind":"死亡","Target":2,"Actor":-1,"HpLoss":0,"HpAfter":0,"ShieldAfter":0,"TemporaryShieldAfter":0,"SuppressHitReaction":false}]