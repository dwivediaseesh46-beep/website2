$path = 'D:\devlopment\python\website\website2\frontend\src\components\EmployeeZoneSection.tsx'
$content = Get-Content $path -Raw
$lines = $content -split "`r?`n"

# Remove lines 619-782 (1-based): the !currentUser ? ... : ( block opening + login form
# After removal, line numbers shift down by (782-619+1) = 164 lines
$startRemove = 619
$endRemove = 782
$lines = $lines[0..($startRemove-1)] + $lines[$endRemove..($lines.Length-1)]

# The old line 1189 (}) is now at line 1189-164 = 1025
# Find the line that is exactly "            )}" and remove it
for ($i = 0; $i -lt $lines.Length; $i++) {
  if ($lines[$i].Trim() -eq ')}') {
    Write-Output "Found closing ternary at line $($i+1): '$($lines[$i])'"
    $lines = $lines[0..($i-1)] + $lines[($i+1)..($lines.Length-1)]
    break
  }
}

$newContent = $lines -join "`n"
Set-Content -Path $path -Value $newContent -Encoding utf8
Write-Output "Done removing login form block"
