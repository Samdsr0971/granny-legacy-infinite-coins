# Granny Legacy Infinite Coins

ماد پول بی‌نهایت برای Granny Legacy نسخه PC **1.8.2** — ساخته‌شده برای رضا.

هدف این نسخه بازی **1.8.2** رضاست. مادهای MelonLoader این بازی روی نسخه‌های
1.7.9 تا 1.8.8 کار کرده‌اند و این ماد هم به فیلد خاصی از یک نسخه وابسته نیست
(فیلد سکه را هنگام اجرا پیدا می‌کند)، ولی هنوز روی PC رضا تست نشده.

A MelonLoader mod that sets the coin balance in Granny Legacy (PC) to
999,999 and keeps it there while you play.

## نصب / Install

1. اول از سیو بازی بکاپ بگیر.
2. [MelonLoader](https://github.com/LavaGang/MelonLoader) نسخه 0.7.3 را روی
   فایل اجرایی بازی نصب کن و بازی را یک بار اجرا کن تا پوشه `Mods` ساخته شود.
3. فایل `GrannyLegacyInfiniteCoins.dll` را داخل پوشه `Mods` بازی کپی کن.
4. بازی را اجرا کن و وارد منو/فروشگاه شو؛ سکه باید 999,999 شود.

## چطور کار می‌کند / How it works

نام دقیق فیلد سکه داخل بازی عمومی نیست، پس ماد هنگام اجرا خودش آن را پیدا
می‌کند: اسمبلی‌های خود بازی را برای فیلدهای عددی شبیه موجودی سکه
(coin/money/currency/…) می‌گردد، کلیدهای رایج PlayerPrefs را که بازی ساخته
باشد چک می‌کند و هر چیزی را که پیدا کند در `MelonLoader/Latest.log` می‌نویسد.

## وضعیت تست / Test status

بیلد در GitHub Actions سبز است، ولی هنوز روی PC رضا تست نشده. اگر سکه عوض
نشد، فایل `MelonLoader/Latest.log` را بفرست تا فیلد دقیق سکه از روی لاگ
هدف گرفته شود.

## Build

```text
dotnet build GrannyLegacyInfiniteCoins.csproj -c Release
```

خروجی: `bin/Release/net472/GrannyLegacyInfiniteCoins.dll`

## ترینر EXE / Trainer EXE (v1.3.0 — Full Trainer)

فقط `GrannyLegacyTrainer.exe` را دانلود و اجرا کن؛ پوشه بازی را خودش پیدا
می‌کند یا ازت می‌پرسد. اگر MelonLoader روی بازی نباشد، خودش نسخه رسمی
0.7.3 متناسب با 32/64 بیتی بودن بازی را دانلود و نصب می‌کند (با چک
SHA-256)، پوشه `Mods` را می‌سازد و DLL پول بی‌نهایت را داخلش نصب می‌کند.
روی نسخه‌های کرکی هم کار می‌کند: فایل‌های خود کرک (مثل `version.dll`)
دست نمی‌خورند و پروکسی MelonLoader با یک اسم آزاد دیگر نصب می‌شود.
گزارش نصب در `GrannyTrainer-install.log` داخل پوشه بازی نوشته می‌شود.

Run `GrannyLegacyTrainer.exe`: it finds or asks for the game folder,
downloads and installs the official MelonLoader 0.7.3 (matching the
game's x86/x64 architecture, SHA-256 verified) if it is missing, creates
the `Mods` folder, and installs the embedded infinite-coins DLL into it.
On cracked copies it leaves the crack's own DLLs untouched and installs
the MelonLoader proxy under a free alternative name.


## v1.3.0 Full Trainer

پول بی‌نهایت + خون بازیکن + تیر بی‌نهایت + آنلاک اسلحه‌ها و اسکین‌ها،
روی نسخه کرکی هم کار می‌کند و آیکون اختصاصی دارد.

Infinite coins + player health + infinite ammo + weapon/skin unlocks,
works on cracked copies, with its own EXE icon.

## v1.4.0 — تک‌فایل آفلاین / Single-file offline trainer

مثل ترینرهای کلاسیک: یک فایل EXE با منوی تیک‌دار (پول، خون، تیر، اسلحه،
اسکین)، بدون لینک و بدون دانلود. MelonLoader و وابستگی‌های Il2Cpp
(Cpp2IL و UnityDependencies نسخه Unity 2022.3.62 بازی 1.8.2) داخل خود
EXE هستند و هنگام نصب در مسیر درست MelonLoader کپی می‌شوند، چون دانلود
Cpp2IL روی PC رضا وسط راه قطع شد (لاگ 2026-12-21). تیک‌های منو در
`UserData/GrannyTrainer.cfg` ذخیره می‌شوند.

One EXE with a tick-box menu; MelonLoader, Cpp2IL
2022.1.0-pre-release.21, its StrippedCodeRegSupport plugin and the Unity
2022.3.62 dependencies are embedded (pinned + SHA-256 checked at build
time by `trainer/fetch-offline-deps.ps1`) and seeded into
`MelonLoader/Dependencies/Il2CppAssemblyGenerator/`, with `Config.cfg`
versions pre-written and `force_offline_generation = true`, so first
launch needs no GitHub download. In-game features still need Reza's test.
