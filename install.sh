#!/bin/sh
# Installs auspex, auspex-view and the nb they were released with, from a GitHub release, on Linux (x64 or arm64).
#   curl -fsSL https://raw.githubusercontent.com/breitreiter/auspex/master/install.sh | sh
#   curl -fsSL …/install.sh | AUSPEX_VERSION=0.4.0 sh      # a given release, not the latest
# Into ~/.local/share/auspex/<version>, linked from ~/.local/bin (AUSPEX_PREFIX moves both). Nothing else on the
# machine is touched. The archive's checksum is checked against the release's SHA256SUMS before it is unpacked.
set -eu

repo=breitreiter/auspex
prefix=${AUSPEX_PREFIX:-$HOME/.local}

fail() { echo "auspex install: $*" >&2; exit 1; }

[ "$(uname -s)" = Linux ] || fail "the binaries are for Linux; on $(uname -s), build from source (see the README)"
case $(uname -m) in
  x86_64|amd64) rid=linux-x64 ;;
  aarch64|arm64) rid=linux-arm64 ;;
  *) fail "no binary for $(uname -m); build from source (see the README)" ;;
esac
command -v curl >/dev/null || fail "curl is needed"
command -v sha256sum >/dev/null || fail "sha256sum is needed"

version=${AUSPEX_VERSION:-}
if [ -z "$version" ]; then
  version=$(curl -fsSL "https://api.github.com/repos/$repo/releases/latest" |
    sed -n 's/.*"tag_name": *"v\([^"]*\)".*/\1/p' | head -n 1)
  [ -n "$version" ] || fail "could not find the latest release of $repo"
fi

name=auspex-$version-$rid
base=https://github.com/$repo/releases/download/v$version
tmp=$(mktemp -d)
trap 'rm -rf "$tmp"' EXIT

echo "auspex $version for $rid"
curl -fsSL -o "$tmp/$name.tar.gz" "$base/$name.tar.gz" || fail "no $name.tar.gz in release v$version"
curl -fsSL -o "$tmp/SHA256SUMS" "$base/SHA256SUMS" || fail "no SHA256SUMS in release v$version"
(cd "$tmp" && grep " $name.tar.gz\$" SHA256SUMS | sha256sum -c --quiet -) || fail "checksum mismatch for $name.tar.gz"

dest=$prefix/share/auspex/$version
rm -rf "$dest"
mkdir -p "$dest" "$prefix/bin"
tar -xzf "$tmp/$name.tar.gz" -C "$dest" --strip-components=1
ln -sf "$dest/auspex" "$prefix/bin/auspex"
ln -sf "$dest/auspex-view" "$prefix/bin/auspex-view"
ln -sf "$dest/nb/nb" "$prefix/bin/nb"

echo "installed in $dest, linked from $prefix/bin: auspex, auspex-view, nb"
echo "the docs, skills and example exams of this release: git clone --branch v$version https://github.com/$repo"
echo "for nb through Harbor, exams/auspex.json harbor.nb is $dest/nb"
case ":$PATH:" in *":$prefix/bin:"*) ;; *) echo "$prefix/bin is not on PATH: add it" ;; esac
command -v git >/dev/null || echo "auspex needs git, which is not installed"
# ldconfig is in sbin, which a user's PATH may lack (Debian)
{ PATH="$PATH:/usr/sbin:/sbin" ldconfig -p 2>/dev/null || true; } | grep -q "libssl\.so\.3" || echo "auspex needs OpenSSL 3 (libssl3 or openssl-libs), which was not found"
