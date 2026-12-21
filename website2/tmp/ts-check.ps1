cd "D:\devlopment\python\website\website2/frontend"
npx tsc --noEmit --pretty false > "C:\Users\Aseesh Kumar\AppData\Local\Temp\kilo\ts-errors.txt" 2>&1
$errors = Get-Content "C:\Users\Aseesh Kumar\AppData\Local\Temp\kilo\ts-errors.txt"
if ($errors.Count -gt 0) {
  Write-Output "TypeScript Errors:"
  $errors | ForEach-Object { Write-Output "$_" }
} else {
  Write-Output "No TypeScript errors!"
}
