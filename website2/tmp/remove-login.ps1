$path = 'D:\devlopment\python\website\website2\frontend\src\components\EmployeeZoneSection.tsx'
$content = Get-Content $path -Raw

$lines = $content -split "`r?`n"

# Find the start line: "            {!currentUser ? ("
$startIdx = -1
for ($i = 0; $i -lt $lines.Length; $i++) {
  if ($lines[$i].Trim() -eq '{!currentUser ? (') {
    $startIdx = $i
    break
  }
}
if ($startIdx -lt 0) {
  Write-Output "Could not find start line '{!currentUser ? ('"
  exit 1
}

# Find the end: line with "            ) : ("  
$ternaryEndIdx = -1
for ($i = $startIdx; $i -lt $lines.Length; $i++) {
  if ($lines[$i].Trim() -eq ') : (') {
    $ternaryEndIdx = $i
    break
  }
}
if ($ternaryEndIdx -lt 0) {
  Write-Output "Could not find end line ') : ('"
  exit 1
}

# The currentUser branch starts at ternaryEndIdx + 1, which is "<>"
# We need to find where that branch ends to remove the whole conditional
# But for now, let's just replace the conditional structure:
# Remove from startIdx to ternaryEndIdx inclusive, keep the currentUser branch

# Remove lines startIdx through ternaryEndIdx
# Keep currentUser branch from ternaryEndIdx+1
$lines = $lines[0..($startIdx-1)] + $lines[($ternaryEndIdx+1)..($lines.Length-1)]

$newContent = $lines -join "`n"
Set-Content -Path $path -Value $newContent -Encoding utf8
Write-Output "Removed lines $($startIdx+1) to $($ternaryEndIdx+1)"
Write-Output "Done"
