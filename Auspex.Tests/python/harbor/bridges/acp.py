"""A stand-in for Harbor's ACP bridge module: the pin and the install oracle_user.py replaces."""

ACPX_NPM_VERSION = "0.11.2"


async def install_acpx(environment) -> None:
    raise AssertionError("Harbor's install ran: it reaches the network")
