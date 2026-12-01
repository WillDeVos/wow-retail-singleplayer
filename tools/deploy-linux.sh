#!/usr/bin/env bash
# SPDX-License-Identifier: GPL-2.0-or-later
# Stage verified native Linux server artifacts. DRY RUN by default.
set -Eeuo pipefail

usage() {
  cat <<'HELP'
Usage: bash tools/deploy-linux.sh --archive ABSOLUTE_PATH --target SSH_ALIAS --dest ABSOLUTE_REMOTE_DIR [--apply] [--activate]
Default: validation and dry-run only. --apply: staged upload/extract.
--activate requires --apply and switches the 'current' symlink without restarting services.
The remote SSH user must own the destination. Never run as root. No sudo.
HELP
}
archive=''
target=''
dest=''
apply=0
activate=0
while (( $# )); do
  case "$1" in
    --archive) [[ $# -ge 2 ]] || { usage >&2; exit 2; }; archive="$2"; shift 2 ;;
    --target) [[ $# -ge 2 ]] || { usage >&2; exit 2; }; target="$2"; shift 2 ;;
    --dest) [[ $# -ge 2 ]] || { usage >&2; exit 2; }; dest="$2"; shift 2 ;;
    --apply) apply=1; shift ;;
    --activate) activate=1; shift ;;
    --help|-h) usage; exit 0 ;;
    *) echo "Unknown argument: $1" >&2; exit 2 ;;
  esac
done
[[ $activate -eq 0 || $apply -eq 1 ]] || { echo '--activate requires --apply' >&2; exit 2; }
[[ "$(uname -s)" == Linux ]] || { echo 'Run from the Linux build guest.' >&2; exit 2; }
for cmd in tar sha256sum python3 ssh scp sed; do
  command -v "$cmd" >/dev/null 2>&1 || { echo "Missing required tool: $cmd" >&2; exit 2; }
done
[[ "$archive" = /* && -f "$archive" && "$archive" == *.tar.gz ]] || {
  echo 'Specify an absolute .tar.gz artifact path.' >&2; exit 2;
}
[[ -f "$archive.sha256" ]] || { echo 'Missing SHA256 sidecar.' >&2; exit 2; }
[[ "$target" =~ ^[a-zA-Z0-9][a-zA-Z0-9_.@-]*$ && "$target" != *..* ]] || {
  echo 'SSH target must be an alias or user@host without shell metacharacters.' >&2; exit 2;
}
[[ "$dest" =~ ^/[a-zA-Z0-9_./-]+$ && "$dest" != / && "$dest" != *..* && "$dest" != *'//'* ]] || {
  echo 'Remote destination must be a safe absolute path, not /.' >&2; exit 2;
}
archive_name="$(basename "$archive")"
release_id="${archive_name%.tar.gz}"
[[ "$release_id" =~ ^[a-zA-Z0-9][a-zA-Z0-9._-]*$ ]] || {
  echo 'Invalid archive basename.' >&2; exit 2;
}
(cd "$(dirname "$archive")" && sha256sum -c "${archive_name}.sha256")

# Permit regular files and directories only; prohibit links/traversal.
python3 - "$archive" <<'PY'
import sys, tarfile
with tarfile.open(sys.argv[1], 'r:gz') as archive:
    names = set()
    for member in archive:
        name = member.name.rstrip('/')
        pieces = name.split('/')
        if (name in names or not (name == 'server' or name.startswith('server/')) or any(p in ('', '.', '..') for p in pieces) or not (member.isfile() or member.isdir())):
            sys.exit('Unsafe or duplicate tar member: ' + name)
        names.add(name)
    if 'server/bin/worldserver' not in names or 'server/bin/bnetserver' not in names or 'server/BUILD-METADATA.txt' not in names:
        sys.exit('Required executable or metadata missing from archive')
PY
meta="$(tar -xOzf "$archive" server/BUILD-METADATA.txt)"
expected_os_id="$(printf '%s\n' "$meta" | sed -n 's/^os_id=//p')"
expected_os_version="$(printf '%s\n' "$meta" | sed -n 's/^os_version=//p')"
[[ "$expected_os_id" =~ ^[a-z0-9]+$ && "$expected_os_version" =~ ^[0-9.]+$ ]] || {
  echo 'Build metadata lacks a valid distro/version.' >&2; exit 2;
}

if (( ! apply )); then
  echo "DRY RUN ONLY: archive $archive_name verified locally."
  echo 'Would use the selected SSH destination for a staged release; no network, files or services changed.'
  exit 0
fi
# Remote shell input is constructed ONLY from validated, literal-safe tokens.
remote_os="$(ssh -o BatchMode=yes -o StrictHostKeyChecking=yes "$target" '. /etc/os-release; printf "%s:%s" "$ID" "$VERSION_ID"')"
[[ "$remote_os" == "$expected_os_id:$expected_os_version" ]] || {
  echo 'Remote OS version differs from the Linux build environment; deployment refused.' >&2; exit 1;
}
remote_arch="$(ssh -o BatchMode=yes -o StrictHostKeyChecking=yes "$target" 'uname -m')"
[[ "$remote_arch" == x86_64 ]] || { echo 'Remote CPU architecture mismatch.' >&2; exit 1; }
remote_root="${dest%/}"
remote_release="$remote_root/releases/$release_id"
ssh -o BatchMode=yes -o StrictHostKeyChecking=yes "$target" \
  "test ! -e '$remote_release' && mkdir -p '$remote_root/incoming' '$remote_root/releases'"
scp -o BatchMode=yes -o StrictHostKeyChecking=yes "$archive" "$archive.sha256" \
  "$target:$remote_root/incoming/"
ssh -o BatchMode=yes -o StrictHostKeyChecking=yes "$target" \
  "set -eu; cd '$remote_root/incoming'; sha256sum -c '${archive_name}.sha256'; test ! -e '$remote_release'; mkdir '$remote_release'; tar -xzf '$archive_name' -C '$remote_release'; test -x '$remote_release/server/bin/worldserver'; test -x '$remote_release/server/bin/bnetserver'"
echo 'Artifact transferred and extracted. No service restarted.'
if (( activate )); then
  ssh -o BatchMode=yes -o StrictHostKeyChecking=yes "$target" \
    "set -eu; test ! -e '$remote_root/current.next'; test ! -e '$remote_root/current' || test -L '$remote_root/current'; ln -s 'releases/$release_id/server' '$remote_root/current.next'; mv -Tf '$remote_root/current.next' '$remote_root/current'"
  echo 'current symlink switched; running services were not restarted.'
else
  echo 'NOT ACTIVATED. Explicit --activate is required for a symlink switch.'
fi
