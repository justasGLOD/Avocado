$ErrorActionPreference = "Stop"

$folder = Join-Path $env:LOCALAPPDATA "AvocadoPortfolio\DemoJournals"
New-Item -ItemType Directory -Path $folder -Force | Out-Null

$today = [DateTime]::Today
$rng = [System.Random]::new(42)
$culture = [System.Globalization.CultureInfo]::GetCultureInfo("lt-LT")
$encoding = [System.Text.UTF8Encoding]::new($true)

$dates = @(
    for ($i = 179; $i -ge 0; $i--) {
        $today.AddDays(-$i)
    }

    for ($i = 1; $i -le 30; $i++) {
        $today.AddDays($i).AddYears(-1)
    }
) | Sort-Object -Unique

$generated = 0

foreach ($day in $dates) {

    if ($day.Month -eq 1 -and $day.Day -eq 1) {
        continue
    }

    $dateCode = $day.ToString("yyyyMMdd")
    $path = Join-Path $folder "DEMO_${dateCode}_001.txt"

    if (Test-Path $path) {
        continue
    }

    $lines = [System.Collections.Generic.List[string]]::new()
    $number = 0

    foreach ($employee in @("EmployeeA", "EmployeeB")) {

        for ($i = 0; $i -lt 6; $i++) {

            $number++
            $id = "{0}{1:000}" -f $dateCode, $number

            $net = [decimal]($rng.Next(1500, 12000)) / 100
            $gross = [Math]::Round($net * 1.21, 2)
            $tax = $gross - $net

            $netText = $net.ToString("0.00", $culture)
            $grossText = $gross.ToString("0.00", $culture)
            $taxText = $tax.ToString("0.00", $culture)

            $stamp = $day.AddHours(9).AddMinutes($number * 10)
            $stampText = $stamp.ToString("yyyy-MM-dd HH:mm:ss")

            $refund = ($number -eq 12 -and $day.Day % 4 -eq 0)

            if ($refund) {
                $lines.Add("Nefiskalinis Grąžinimas")
                $lines.Add("GRĄŽINAMA SUMA $grossText")
            } else {
                $lines.Add("Fiskalinis")
                $lines.Add("MOKĖTI $grossText")
            }

            $lines.Add("Kvitas Nr. $id")
            $lines.Add("EKA Nr.: DEMO-001")
            $lines.Add($stampText)
            $lines.Add("Kasininkas: $employee")
            $lines.Add("A=PVM 21% | $grossText | $netText | $taxText")
            $lines.Add("-- SAUGOS MODULIO PARAŠO PABAIGA --")
            $lines.Add("")
        }
    }

    [System.IO.File]::WriteAllLines(
        $path,
        $lines.ToArray(),
        $encoding
    )

    $generated++
}

Write-Host "Demo journals generated: $generated" -ForegroundColor Green
Write-Host "Location: $folder"
