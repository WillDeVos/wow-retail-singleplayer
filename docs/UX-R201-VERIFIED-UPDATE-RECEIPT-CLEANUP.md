# R201: verified terminal update receipt cleanup

Status: implementation in a draft branch; hosted validation pending.

R200 exposed an explicit recovery action for verified **missing** and **partial** native self-update states. A preserved transaction receipt can also remain after a successful update, completed rollback, or interruption before the old executable was moved. Those **prepared**, **complete**, and **restored** states need a different operation: remove the stale receipt after validating it, without replacing an executable.

The original WPF Releases & updates workspace now offers **Clear verified update receipt** for those three terminal states. The existing **Recover previous launcher** label remains for missing/partial states. Both are hidden unless the receipt and preserved helper pass the existing path and SHA-256 checks. Choosing either action requires Yes/No approval; the UI re-inspects the receipt after approval and refuses if its state changed. The helper independently rechecks its receipt and recorded helper bytes. For prepared/complete/restored states, the existing service removes only the receipt. It does not move, overwrite, or restore an executable.

The C# synthetic policy suite covers prepared, missing, partial, complete, restored, and tampered states. The native WPF probe checks labels, helper absence, touch target and viewport at simulated 100%, 125%, and 150% 1920×1080 display density without clicking the action. Hosted Windows CI should publish the original WPF launcher, compile the synthetic policy and run the visual-tree probe in runner temp.

No owner launcher, original client/vault copy, game process, DELL, running server, database, SSH credential, streaming host, or live account is accessed. No release, install, deployment, merge, or compatibility claim is included.
