# Slice 510: RTST is in maintenance mode (Slice 507). Every device, emulator and VM test script that takes an app dot-sources this
# first and calls Assert-RtstTestsAllowed $App before any lease, build, install or device call.
# The only way past it is RTST_ALLOW_TESTS=1, for a run the owner asked for. Dino is never stopped.
function Assert-RtstTestsAllowed([string]$App) {
    if ($App -ne 'rtst') { return }   # -ne is case-insensitive in PowerShell
    if ($env:RTST_ALLOW_TESTS -eq '1') { return }
    throw 'RTST is in maintenance mode (Slice 507): no RTST device, emulator or VM tests. Set RTST_ALLOW_TESTS=1 only for a run the owner asked for.'
}
