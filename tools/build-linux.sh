#!/usr/bin/env bash
# SPDX-License-Identifier: GPL-2.0-or-later
# Build native x86_64 Linux TrinityCore binaries inside a Linux environment.
set -Eeuo pipefail

usage() {
  cat <<'HELP'
Usage: bash tools/build-linux.sh --workspace ABSOLUTE_PATH [--jobs N]
Run on native Ubuntu 26.04, preferably a free GitHub-hosted runner. Requires Git, Clang,
CMake >= 3.24, Ninja, patchelf, file, MySQL client, OpenSSL and Boost.
Clones the owner-maintained TrinityCore/master fork at the EXACT pinned commit.
Builds worldserver and bnetserver. Creates Linux tar.gz + SHA256.
No database changes, server starts or remote deployments.
HELP
}
workspace=''
jobs=4
while (( $# )); do
  case "$1" in
    --workspace) [[ $# -ge 2 ]] || { usage >&2; exit 2; }; workspace="$2"; shift 2 ;;
    --jobs) [[ $# -ge 2 ]] || { usage >&2; exit 2; }; jobs="$2"; shift 2 ;;
    --help|-h) usage; exit 0 ;;
    *) printf 'Unknown argument: %s\n' "$1" >&2; usage >&2; exit 2 ;;
  esac
done
[[ "$(uname -s)" == Linux && "$(uname -m)" == x86_64 ]] || {
  echo 'Requires Linux x86_64, not Windows Git Bash.' >&2; exit 2;
}
[[ "$workspace" = /* && "$workspace" != '/' && "$workspace" != */../* && "$workspace" != *'/..' && "$workspace" != *'//'* ]] || {
  echo 'Provide a safe absolute workspace outside the repository.' >&2; exit 2;
}
[[ "$jobs" =~ ^[1-9][0-9]*$ && "$jobs" -le 16 ]] || { echo '--jobs must be 1..16' >&2; exit 2; }

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd -P)"
case "$workspace/" in
  "$root/"*) echo 'Workspace must be outside the Git repository.' >&2; exit 2 ;;
esac
for tool in git cmake ninja clang clang++ tar sha256sum sed awk patchelf file; do
  command -v "$tool" >/dev/null 2>&1 || { echo "Missing required tool: $tool" >&2; exit 2; }
done
sha="$(sed '/^[[:space:]]*#/d; /^[[:space:]]*$/d' "$root/config/upstream.lock" | tr -d '[:space:]')"
[[ "$sha" =~ ^[0-9a-f]{40}$ ]] || { echo 'Invalid upstream.lock commit SHA' >&2; exit 2; }
short="${sha:0:12}"
mkdir -p "$workspace"
workspace="$(cd "$workspace" && pwd -P)"
case "$workspace/" in
  "$root/"*) echo 'Workspace resolves inside the Git repository.' >&2; exit 2 ;;
esac
source_dir="$workspace/trinitycore-src"
build_dir="$workspace/trinitycore-build-$short"
install_dir="$workspace/staging-$short/server"
release_dir="$workspace/releases"
archive="trinitycore-linux-x86_64-$short.tar.gz"

if [[ ! -d "$source_dir/.git" ]]; then
  [[ ! -e "$source_dir" ]] || { echo 'Non-git source directory exists; refusing to overwrite.' >&2; exit 2; }
  git clone --filter=blob:none --single-branch --branch master https://github.com/WillDeVos/TrinityCore.git "$source_dir"
fi
[[ "$(git -C "$source_dir" remote get-url origin)" == 'https://github.com/WillDeVos/TrinityCore.git' ]] || {
  echo 'Unexpected fork origin; refusing to build.' >&2; exit 2;
}
[[ -z "$(git -C "$source_dir" status --porcelain --untracked-files=no)" ]] || {
  echo 'Upstream source has local changes; refusing to overwrite.' >&2; exit 2;
}
git -C "$source_dir" fetch origin master
git -C "$source_dir" checkout --detach "$sha"
git -C "$source_dir" submodule update --init --recursive
actual="$(git -C "$source_dir" rev-parse HEAD)"
[[ "$actual" == "$sha" ]] || { echo 'Source revision does not match lock.' >&2; exit 2; }

cmake -S "$source_dir" -B "$build_dir" -G Ninja \
  -DCMAKE_BUILD_TYPE=RelWithDebInfo \
  -DCMAKE_C_COMPILER=clang -DCMAKE_CXX_COMPILER=clang++ \
  -DCMAKE_INSTALL_PREFIX="$install_dir" \
  -DSERVERS=ON -DSCRIPTS=static -DTOOLS=ON \
  -DCOPY_CONF=ON -DBUILD_TESTING=OFF
cmake --build "$build_dir" --parallel "$jobs"
cmake --install "$build_dir"

for executable in worldserver bnetserver; do
  path="$install_dir/bin/$executable"
  [[ -f "$path" && -x "$path" ]] || { echo "Missing expected Linux binary: $executable" >&2; exit 1; }
  file "$path" | grep -q 'ELF 64-bit' || { echo "Not an ELF binary: $executable" >&2; exit 1; }
done
# Remove build-host absolute ELF RPATHs for relocation.
while IFS= read -r -d '' candidate; do
  if file -b "$candidate" | grep -q '^ELF' && patchelf --print-rpath "$candidate" >/dev/null 2>&1; then
    patchelf --set-rpath '$ORIGIN:$ORIGIN/../lib' "$candidate"
  fi
done < <(find "$install_dir" -type f -print0)
# Never package live credentials or edited runtime configuration.
if find "$install_dir" -type f \( -name '*.conf' -o -name '*.env' -o -name 'id_rsa' -o -name 'id_ed25519' \) | grep -q .; then
  echo 'Live configuration or credentials found in staging; refusing to package.' >&2
  exit 1
fi
# shellcheck source=/dev/null
. /etc/os-release
printf 'upstream=%s\nsource=https://github.com/WillDeVos/TrinityCore\narch=x86_64\nos_id=%s\nos_version=%s\nclient_compatibility=UNVERIFIED\n' \
  "$sha" "${ID:-unknown}" "${VERSION_ID:-unknown}" > "$install_dir/BUILD-METADATA.txt"
mkdir -p "$release_dir"
[[ ! -e "$release_dir/$archive" ]] || { echo 'Artifact already exists; refusing overwrite.' >&2; exit 1; }
tar -C "$(dirname "$install_dir")" -czf "$release_dir/$archive" server
(cd "$release_dir" && sha256sum "$archive" > "$archive.sha256")
printf 'LINUX_BUILD_CREATED=%s\nSHA256_FILE=%s\n' "$release_dir/$archive" "$release_dir/$archive.sha256"
echo 'Artifact NOT deployed; client compatibility remains UNVERIFIED.'
