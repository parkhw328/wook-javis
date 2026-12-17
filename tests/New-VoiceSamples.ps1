# Run in Windows PowerShell with a Korean desktop voice installed.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Speech
$folder = Join-Path $PSScriptRoot '..\artifacts\voice-samples'
New-Item -ItemType Directory -Path $folder -Force | Out-Null
$examples = [ordered]@{
    'seven.wav' = '숫자 칠 버튼을 눌러 주세요.'
    'zero.wav' = '숫자 영 버튼을 눌러 주세요.'
    'read.wav' = '화면을 읽어 주세요.'
    'buttons.wav' = '버튼 목록 알려 줘.'
    'name.wav' = '이름 칸에 서울 입력해 주세요.'
}
$synth = [System.Speech.Synthesis.SpeechSynthesizer]::new()
try {
    $culture = [Globalization.CultureInfo]::GetCultureInfo('ko-KR')
    $voice = $synth.GetInstalledVoices($culture) | Where-Object Enabled | Select-Object -First 1
    if (-not $voice) { throw '한국어 데스크톱 음성이 필요합니다.' }
    $synth.SelectVoice($voice.VoiceInfo.Name)
    $format = [System.Speech.AudioFormat.SpeechAudioFormatInfo]::new(
        16000, [System.Speech.AudioFormat.AudioBitsPerSample]::Sixteen, [System.Speech.AudioFormat.AudioChannel]::Mono)
    foreach ($entry in $examples.GetEnumerator()) {
        $path = Join-Path $folder $entry.Key
        $synth.SetOutputToWaveFile($path, $format)
        $synth.Speak($entry.Value)
        $synth.SetOutputToNull()
        Write-Output "$path  $($entry.Value)"
    }
}
finally { $synth.Dispose() }
