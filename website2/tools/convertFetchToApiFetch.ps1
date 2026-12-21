$root = "D:\devlopment\python\website\website2\frontend\src"
$files = Get-ChildItem -Recurse -Include *.tsx,*.ts -Path $root -File

foreach ($file in $files) {
  $content = Get-Content -Raw $file.FullName
  if ($content -notmatch 'fetch\(') { continue }
  if ($content -match 'apiFetch') { continue }

  # Replace fetch( with apiFetch(
  $new = $content -replace 'fetch\(', 'apiFetch('

  # Determine import path relative to src
  $dir = Split-Path -Parent $file.FullName
  $depth = ($dir -replace '\\', '/').Split('/').Count
  if ($depth -eq 0) { $rel = './api/client' }
  elseif ($depth -eq 1) { $rel = '../api/client' }
  else { $rel = '../../api/client' }

  $importLine = "import { apiFetch } from '$rel';"

  # Insert after the last import line
  $lines = $new -split "`n"
  $lastImportIdx = -1
  for ($i = 0; $i -lt $lines.Count; $i++) {
    if ($lines[$i] -match '^\s*import\b') { $lastImportIdx = $i }
  }
  if ($lastImportIdx -lt 0) {
    # No imports: prepend
    $lines = @($importLine) + $lines
  } else {
    $lines = $lines[0..($lastImportIdx)] + @($importLine) + $lines[($lastImportIdx+1)..($lines.Count-1)]
  }
  Set-Content -Path $file.FullName -Value ($lines -join "`n") -Encoding UTF8
  Write-Output "Updated $($file.Name)"
}
