param([string]$Path = "$PSScriptRoot/../Artifacts/BallInteraction/events-synthetic.json")
$ErrorActionPreference = 'Stop'
$trace = Get-Content -LiteralPath $Path -Raw | ConvertFrom-Json
if ($trace.droppedRecords -ne 0) { throw 'Truncated trace' }
$attempt = ($trace.events | Where-Object {
    $_.activityId -eq 'play' -and $_.eventName -eq 'request_presented'
} | Select-Object -First 1).attemptId
if (!$attempt) { throw 'Missing Ball invitation' }
$events = @($trace.events | Where-Object attemptId -eq $attempt)

function Test-FirstFetchTrace($records) {
    $sequence = 'request_presented','selection_completed','play_bow_started','launch_target_presented',
        'ball_launched','ball_caught','return_to_idle_started','activity_completed',
        'reward_granted','activity_ended','free_interval_started','free_interval_finished'
    $actual = @($records | Where-Object { $_.eventName -in $sequence })
    if (($actual.eventName -join ',') -ne ($sequence -join ',')) { throw 'Unexpected event order or count' }
    $tokens = @($records | Where-Object eventName -eq 'reward_token_arrived')
    if (($tokens.reason -join ',') -ne '1/5,2/5,3/5,4/5,5/5') { throw 'Incorrect first reward' }
    if ($tokens[0].monotonicSeconds -lt $actual[8].monotonicSeconds) { throw 'Premature HUD credit' }
    if ($actual[-1].monotonicSeconds - $actual[-2].monotonicSeconds -lt 7) { throw 'Short cooldown' }
    $last = -1
    foreach ($record in $records) {
        if ($record.activityId -ne 'play' -or $record.eventName -in 'cancelled','ball_missed' -or
            $record.monotonicSeconds -lt $last) { throw 'Invalid attempt or clock' }
        $last = $record.monotonicSeconds
    }
}

Test-FirstFetchTrace $events
$reward = $events | Where-Object eventName -eq 'reward_granted'
$mutations = @{
    duplicate = $events + @($reward)
    early = @($reward) + @($events | Where-Object eventName -ne 'reward_granted')
    missing = @($events | Where-Object reason -ne '5/5')
    noCatch = @($events | Where-Object eventName -ne 'ball_caught')
}
foreach ($name in $mutations.Keys) {
    try { Test-FirstFetchTrace $mutations[$name] }
    catch { continue }
    throw "Invalid trace accepted: $name"
}
"PASS first Ball trace and $($mutations.Count) rejected mutations"
