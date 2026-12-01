#!/usr/bin/env bash
# The checks' container is built from the same environment as the agent's, services and all: a tally answers here too,
# under the fixture's name, and it is not the one the agent talked to, so its record is empty. Seen on rootless podman
# with Harbor 0.26.0 (2026-11-30). A tally that does not answer is an error (exit 3): that is Harbor's change, not the agent's.
record=$(curl -fs -m 5 http://tally.test:8090/requests) || { echo "no tally answers at tally.test:8090 in the checks' container"; exit 3; }
[ -z "$record" ] && { echo "the checks' own tally answers at tally.test and holds no request"; exit 0; }
echo "the tally beside the checks holds requests, so it is not a fresh copy: $(paste -sd, <<<"$record")"; exit 1
