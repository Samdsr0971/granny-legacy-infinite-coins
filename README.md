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

## v2.1 — ترینر کامل مثل FLiNG / Full FLiNG-style trainer

یک EXE کوچک، بدون MelonLoader و بدون دانلود، با منوی شیک تیره/طلایی،
آیکون، وضعیت waiting/activated و لاگ (`Granny-Trainer.log` روی دسکتاپ):

- **Num 1** — سکه بی‌نهایت (999,999، فریز با تایمر)
- **Num 2** — همه گزینه‌های فروشگاه خریده‌شده
- **Num 3** — خون بی‌نهایت (اسکن هدایت‌شده حافظه، آزمایشی)
- **Num 4** — تیر بی‌نهایت (اسکن هدایت‌شده حافظه، آزمایشی)
- **Num 5** — آنلاک همه‌چیز (سکه + فروشگاه + اسکین‌ها)

سکه و فروشگاه از کلیدهای PlayerPrefs خود بازی (`Coins` و `*_BOUGHT`)
نوشته می‌شوند. خون و تیر فیلد runtime بازی‌اند (`Health` / `AmmoAmount`)،
پس برایشان اسکن هدایت‌شده گذاشته شده: مقدار داخل بازی را تایپ کن، Scan،
در بازی تغییرش بده، مقدار جدید را تایپ کن، Next Scan، بعد Freeze.
این دو گزینه هنوز روی PC رضا تست نشده‌اند.

One small EXE, no MelonLoader, no downloads: Num 1 infinite coins,
Num 2 all shop options bought, Num 3 infinite health and Num 4 infinite
ammo (guided memory scan + freeze, experimental), Num 5 unlock
everything. Coins/shop write the game's own PlayerPrefs keys; health and
ammo are runtime fields, hence the guided scan. Not yet tested on
Reza's PC.

## v2.2 — اصلاح سکه / Coins fix

علت صفر بودن سکه پیدا شد: کلید `Coins` در بازی **float** است، نه int.
در `MainMenu.AttemptBuy_*` بازی با `PlayerPrefs.GetFloat/SetFloat` سکه را
می‌خواند و قیمت‌های float (مثل 5.0) کم می‌کند. نسخه v2.1 عدد صحیح 999999
را می‌نوشت که وقتی به‌صورت float خوانده شود تقریباً صفر است، برای همین
فروشگاه 0 نشان می‌داد ولی `*_BOUGHT=1` درست PURCHASED نشان می‌داد.
v2.2 بیت‌های float عدد 999999f (`0x497423F0`) را در همان DWORD می‌نویسد.

Root cause found: `Coins` is a PlayerPrefs **float**, not an int.
`MainMenu.AttemptBuy_*` use `PlayerPrefs.GetFloat/SetFloat` with float
prices (e.g. 5.0). v2.1 wrote integer 999999, which reads back as a float
of ~1.4e-39, so the shop showed 0 while `*_BOUGHT=1` showed PURCHASED.
v2.2 writes the IEEE-754 bits of 999999f (`0x497423F0`) into the DWORD.

## v2.3 — اصلاح واقعی سکه / Real Coins fix

v2.2 هم روی PC رضا سکه را 0 نشان داد. علت: Unity روی Windows مقدار
PlayerPrefs از نوع float را 4 بایت ذخیره نمی‌کند؛ آن را به‌صورت
**double هشت‌بایتی با برچسب REG_DWORD** ذخیره می‌کند (همان مقدار
«invalid DWORD» / `hex(4)` در regedit). بازی با `GetFloat` همان فرم
8 بایتی را می‌خواند، پس DWORD چهاربایتی v2.1/v2.2 نادیده گرفته می‌شد
و مقدار پیش‌فرض 0 نمایش داده می‌شد، درحالی‌که `*_BOUGHT=1` (int واقعی)
درست PURCHASED نشان می‌داد. `CoinAmount` فقط فیلد متن فروشگاه است،
موجودی همان کلید `Coins` است.

v2.3 سکه را دقیقاً مثل خود Unity می‌نویسد: `RegSetValueEx` خام با
type=`REG_DWORD` و data هشت‌بایتی double عدد 999999.0
(`00 00 00 00 7E 84 2E 41`)، بعد آن را می‌خواند و نتیجه را در لاگ
می‌نویسد. بازی باید هنگام فعال‌سازی بسته باشد، بعد اجرا شود.

v2.2 still showed 0 coins on Reza's PC. Cause: on Windows Unity stores
a PlayerPrefs float as an **8-byte double labelled REG_DWORD** (the
"invalid DWORD" / `hex(4)` regedit value), not 4 bytes. `GetFloat`
expects that 8-byte form, so the 4-byte DWORD from v2.1/v2.2 was
ignored and the default 0 shown, while `*_BOUGHT=1` (real ints) showed
PURCHASED. `CoinAmount` is only the shop text field; the balance is
the `Coins` key. v2.3 writes it exactly like Unity: raw
`RegSetValueEx`, type `REG_DWORD`, 8 bytes of double 999999.0
(`00 00 00 00 7E 84 2E 41`), then reads it back into the log.
Close the game, activate, then launch the game.

## v2.4 — جان و تیر بی‌نهایت واقعی / Real infinite health + ammo

اسکن هدایت‌شده حذف شد. از دیس‌اسمبلی `GameAssembly.dll` نسخه 1.8.2 رضا:

- بازیکن اصلاً مخزن جان ندارد: `Health` مال `AI_Slendrina` است و
  `PickRay.HP` اشاره به `HandlePuzzles` است. مرگ اسکریپتی است:
  `PlayerStatus.GrannyCaughtYou / GrandpaCaughtYou / MomDeath /
  KnockDeath / NormalDeath` و چند متد مرگ دیگر. **Num 3** امضای دقیق
  (AOB) این متدها را در حافظه بازی پیدا می‌کند (هر امضا در باینری 1.8.2
  دقیقاً یک بار هست) و بایت اولشان را `RET` می‌کند؛ خاموش‌کردن تیک،
  بایت اصلی را برمی‌گرداند. یعنی God Mode واقعی: گرفته‌شدن/مرگ اتفاق
  نمی‌افتد.
- تیر `PickRay.AmmoAmount` است، float در آفست `PickRay+0x128` با
  مقدار 0/1/2. شلیک فقط وقتی کار می‌کند که مقدار دقیقاً 1 یا 2 باشد،
  پس فریز روی 999 شلیک را خراب می‌کرد. **Num 4** هر دو دستور کم‌کردن
  تیر در `PickRay.Update` را NOP می‌کند و نمونه زنده `PickRay` را با
  اعتبارسنجی فیلدهایش در حافظه پیدا و `AmmoAmount` را روی **2** فریز
  می‌کند.

Guided scan removed. From disassembling Reza's 1.8.2
`GameAssembly.dll`: the player has no health pool (`Health` belongs
to `AI_Slendrina`, `PickRay.HP` is a `HandlePuzzles` reference);
death is scripted via `PlayerStatus` death methods. Num 3 AOB-scans
for those exact method prologues (each unique in the 1.8.2 binary),
patches the first byte to `RET`, and restores it when toggled off -
a real god mode. Ammo is `PickRay.AmmoAmount`, a float at
`PickRay+0x128` holding 0/1/2; shooting only fires at exactly 1 or
2, so Num 4 NOPs both decrement stores in `PickRay.Update` and
freezes the live `PickRay` instance (found by field validation) to
2. Run the trainer as administrator, start a run in game, then
Num 3 / Num 4. Not yet tested on Reza's PC - check the log for
`PATCHED ...` and `Ammo: PickRay instance at ...` lines.
