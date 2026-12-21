# Granny Legacy Infinite Coins

ماد پول بی‌نهایت برای Granny Legacy نسخه PC — ساخته‌شده برای رضا.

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
