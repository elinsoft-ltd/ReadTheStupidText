# Slice 518 item 24: the `-App auto` app list of run-flows.ps1, as a function so a self-test can read it (test-auto-apps.ps1).
# Slice 510: RTST is in maintenance mode, so an RTST app is dropped from the list (skipped, not failed) unless RTST_ALLOW_TESTS=1.
function Select-AutoApps([string[]]$Touched) {
    $apps = @($Touched | Where-Object { $_ -and "$_".Trim() } | ForEach-Object { "$_".Trim() })
    if ($env:RTST_ALLOW_TESTS -ne '1') { $apps = @($apps | Where-Object { "$_" -ne 'rtst' }) }
    return @($apps)
}
