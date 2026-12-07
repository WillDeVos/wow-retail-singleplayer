# R196 — Read-only account review before player changes

## Player flow

The Players workspace now presents **List accounts (read-only)** first. Create and reset remain disabled until a successful account listing confirms the current account service. The listing result is short-lived (two minutes) and applies only to the same selected local/remote server identity and SOAP administrator username.

Changing the administrator username/password or toggling local/remote transport clears the review. The launcher also compares the current saved host, SSH port, user, platform and pinned host fingerprint at click time. Failed, stale, future-dated, mismatched, or in-progress observations cannot enable a mutation. Each create/reset still requires the existing separate Yes/No confirmation and original loopback/pinned-SSH path.

## Test scope

Native C# policy tests cover validity, two-minute expiry, clock reversal, failed listing, busy operations, and the requirement for a read-only review. The original WPF probe uses only synthetic input and direct test-only state injection; it never contacts SOAP or SSH. Python source checks cover the real WPF button order and gating. The first hosted C# run caught a case-sensitive wording expectation in the no-connection guidance; the policy now uses the explicit capitalized sentence. Exact-head hosted validation is pending.

## Boundaries

No live player list, account create/reset, SSH connection, server, SQL, DELL, client/vault, installed launcher or physical RP6 was accessed. The policy does not claim that remote account management has been accepted on a live server. It introduces no client-version or gameplay compatibility behavior.
