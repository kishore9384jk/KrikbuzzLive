param([ValidateSet("Groq","Gemini")][string]$Provider = "Groq")
# One real request, no credentials printed. Stop or disable background AI before running this.
$project = Join-Path $PSScriptRoot "../Krikbuzz.Live.API/Krikbuzz.Live.API.csproj"
$secrets = dotnet user-secrets list --project $project
function ReadSetting([string]$Name) {
    $line = $secrets | Where-Object { $_.StartsWith("$Name = ") } | Select-Object -First 1
    if ($line) { return $line.Substring($Name.Length + 3) }
    return ""
}
$key = ReadSetting "${Provider}:ApiKey"
$model = ReadSetting "${Provider}:Model"
if (!$key -or !$model) { throw "Configure $Provider API key and model in API User Secrets." }
$instruction = 'Moderate a cricket chat. Return only JSON {"allowed":true} for safe messages, or {"allowed":false} for abuse.'
if ($Provider -eq "Groq") {
    $uri = "https://api.groq.com/openai/v1/chat/completions"
    $headers = @{ Authorization = "Bearer $key" }
    $body = @{
        model = $model
        messages = @(@{ role = "system"; content = $instruction }, @{ role = "user"; content = "Great cricket shot!" })
        response_format = @{ type = "json_object" }
    }
} else {
    $uri = "https://generativelanguage.googleapis.com/v1beta/models/${model}:generateContent"
    $headers = @{ "x-goog-api-key" = $key }
    $body = @{
        systemInstruction = @{parts = @(@{text = $instruction})}
        contents = @(@{role = "user";parts = @(@{text = "Great cricket shot!"})})
        generationConfig = @{responseMimeType = "application/json"}
    }
}
try {
    $result = Invoke-RestMethod -Uri $uri -Method Post -Headers $headers -ContentType "application/json" -Body ($body | ConvertTo-Json -Depth 12) -TimeoutSec 60
    if ($Provider -eq "Groq") { $text = $result.choices[0].message.content }
    else { $text = ($result.candidates[0].content.parts | Where-Object { !$_.thought } | ForEach-Object {$_.text}) -join "" }
    $verdict = $text | ConvertFrom-Json
    if ($verdict.allowed -isnot [bool]) { throw "No valid boolean moderation verdict returned." }
    Write-Host "$Provider model $model returned a valid verdict: allowed=$($verdict.allowed)"
} catch {
    $status = $_.Exception.Response.StatusCode
    if ($status) { Write-Host "$Provider HTTP status: $([int]$status)" }
    else { Write-Host "$Provider request or parsing failed: $($_.Exception.GetType().Name)" }
    exit 1
}
