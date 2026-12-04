<div align="center">

<img src="docs/logo.png" width="120" alt="Keky logo">

# كي كي | Keky

**محرر أكواد ومفكرة ومشغّل هواتف عبر الشاشة — في تطبيق واحد**
**Code editor, notepad and phone-screen mirror — in one app**

[![Version](https://img.shields.io/github/v/release/hassanein-al-kafaji/Keky?label=version&color=3794ff)](https://github.com/hassanein-al-kafaji/Keky/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/hassanein-al-kafaji/Keky/total?color=2ea44f)](https://github.com/hassanein-al-kafaji/Keky/releases)
[![License: Apache 2.0](https://img.shields.io/badge/license-Apache%202.0-blue.svg)](LICENSE)
![Platform: Windows 10/11](https://img.shields.io/badge/platform-Windows%2010%2F11-0078d4.svg)
![.NET 8](https://img.shields.io/badge/.NET-8-512bd4.svg)
![Open source](https://img.shields.io/badge/open%20source-%E2%9D%A4-e25555.svg)

[![العربية](https://img.shields.io/badge/%D8%A7%D9%84%D9%82%D8%B1%D8%A7%D8%A1%D8%A9%20%D8%A8%D8%A7%D9%84-%D8%B9%D8%B1%D8%A8%D9%8A%D8%A9-2ea44f)](#العربية)
[![English](https://img.shields.io/badge/Read%20in-English-3794ff)](#english)

### [⬇ تحميل المثبّت / Download Setup](https://github.com/hassanein-al-kafaji/Keky/releases/latest/download/KekyNotepad-Setup.exe)

</div>

<p align="center">
  <img src="docs/screenshots/editor-dark.png" width="49%" alt="Dark theme / المظهر الداكن">
  <img src="docs/screenshots/editor-light.png" width="49%" alt="Light theme / المظهر الفاتح">
</p>

<p align="center">
  <img src="docs/screenshots/device.png" width="98%" alt="Phone mirroring and terminal / عرض الهاتف والطرفية">
</p>

<p align="center">
  <img src="docs/screenshots/settings-en.png" width="49%" alt="Settings (English)">
  <img src="docs/screenshots/settings-ar.png" width="49%" alt="الإعدادات (العربية)">
</p>

---

## العربية

**كي كي** برنامج **مفتوح المصدر** ومجاني لنظام ويندوز، يجمع محرر أكواد ومفكرة ومشغّل هواتف عبر الشاشة في تطبيق واحد. يرتبط بالهاتف مباشرةً بوصلة USB واحدة. استفد أقصى استفادة وحقق إنتاجية أكبر.

**المحتويات:** [المزايا](#المزايا) · [التثبيت](#التثبيت) · [اختصارات لوحة المفاتيح](#اختصارات-لوحة-المفاتيح) · [البناء من المصدر](#البناء-من-المصدر) · [المساهمة](#المساهمة) · [الترخيص](#الترخيص)

### المزايا

**المحرر**
- تبويبات متعددة، مع استعادة التبويبات غير المحفوظة عند فتح البرنامج.
- حفظ تلقائي للملفات (اختياري).
- بحث واستبدال، وترقيم الأسطر، والتفاف الأسطر، وتلوين الصيغة.
- اتجاه النص تلقائي أو ثابت (يمين ← يسار / يسار ← يمين)، ويدعم العربية والإنجليزية معًا.
- تكبير وتصغير الخط بـ Ctrl + عجلة الماوس.
- أربعة ثيمات: فاتح، داكن، أسود، سولارايزد.
- واجهة بالعربية والإنجليزية.

**الجهاز والطرفية**
- عرض شاشة الهاتف والتحكم بها داخل البرنامج (scrcpy مضمَّن).
- دعم أكثر من هاتف في وقت واحد.
- لقطة شاشة، تدوير، أزرار الرجوع والرئيسية والتطبيقات الأخيرة، إطفاء الشاشة.
- تسجيل الشاشة، تثبيت APK، إرسال الملفات بالسحب والإفلات، عرض logcat.
- اتصال لاسلكي عبر Wi-Fi.
- طرفية مدمجة (cmd أو PowerShell) مع إكمال الأوامر وتلوين الأخطاء.

### التثبيت

1. نزّل [`KekyNotepad-Setup.exe`](https://github.com/hassanein-al-kafaji/Keky/releases/latest/download/KekyNotepad-Setup.exe) مباشرةً، أو من صفحة [Releases](https://github.com/hassanein-al-kafaji/Keky/releases).
2. شغّله واتبع المعالج. لا حاجة لتثبيت .NET أو scrcpy.
3. اختياريًا: فعّل خيار إضافة `adb` و`scrcpy` إلى PATH لاستخدامهما من أي نافذة أوامر.

> [!IMPORTANT]
> **تحذير SmartScreen:** عند أول تشغيل قد يعرض ويندوز نافذة زرقاء «Windows protected your PC». سببها أن المثبّت غير موقّع رقميًا (التوقيع الرقمي مدفوع)، وليس لأنه ضار. للمتابعة اضغط **More info** ثم **Run anyway**.
> يمكنك التأكد من سلامة الملف بمقارنة بصمته. الإصدار 1.2:
> `ce6729a58450d1ecc4db39bbdc9c0f8ab15c21f823b090b5bdde068555094c07` (SHA-256)
>
> ```powershell
> Get-FileHash .\KekyNotepad-Setup.exe -Algorithm SHA256
> ```

لتشغيل ميزة الهاتف: فعّل **خيارات المطور ← تصحيح USB** في الهاتف ثم وصّله بالحاسوب.

### اختصارات لوحة المفاتيح

| الاختصار | الوظيفة |
|---|---|
| Ctrl+N / O / S | جديد / فتح / حفظ |
| Ctrl+Shift+S | حفظ باسم |
| Ctrl+W | إغلاق التبويب |
| Ctrl+Shift+T | إعادة فتح تبويب مغلق |
| Ctrl+F / Ctrl+H | بحث / بحث واستبدال |
| Ctrl+, | الإعدادات |
| Ctrl+R | اتجاه النص |
| Ctrl++ / Ctrl+- / Ctrl+0 | حجم الخط |
| Ctrl+D | تبديل المظهر |
| ``Ctrl+` `` | الجهاز والطرفية |

### البناء من المصدر

المتطلبات: ويندوز 10/11 (x64) و[.NET 8 SDK](https://dotnet.microsoft.com/download). هذا للمطورين فقط، فالمستخدم العادي لا يحتاج إلا المثبّت.

```bash
# تشغيل للتطوير
dotnet run

# نسخة مستقلة (ملف واحد يتضمن .NET)
dotnet publish -p:PublishProfile=Portable

# المثبّت (يتطلب Inno Setup 6)
ISCC Installer\KekyNotepad.iss
```

ميزة الهاتف تحتاج ملفات scrcpy: نزّل [scrcpy v3.3.4](https://github.com/Genymobile/scrcpy/releases) وفكّ ضغطه داخل `Tools/scrcpy`.

### المساهمة

المساهمات مرحّب بها: افتح [Issue](https://github.com/hassanein-al-kafaji/Keky/issues) للإبلاغ عن خطأ أو اقتراح ميزة، أو أرسل Pull Request. أي مساهمة تُرسلها تُرخَّص بموجب Apache 2.0 أيضًا.

### الترخيص

الشيفرة المصدرية متاحة للجميع: يمكنك استخدام البرنامج وتعديله وتوزيعه، حتى لأغراض تجارية، بموجب [Apache License 2.0](LICENSE). يُشترط الإبقاء على نص الترخيص وإشعارات حقوق النشر.

يستخدم البرنامج [scrcpy](https://github.com/Genymobile/scrcpy) وadb، وكلاهما بترخيص Apache 2.0. نصوص تراخيصهما في `Tools/licenses`.

---

## English

**Keky Notepad** is a free and **open-source** Windows app that combines a code editor, a notepad and a phone-screen mirror, connected to your phone through a single USB cable. Get the most out of your time and be more productive.

**Contents:** [Features](#features) · [Install](#install) · [Keyboard shortcuts](#keyboard-shortcuts) · [Build from source](#build-from-source) · [Contributing](#contributing) · [License](#license)

### Features

**Editor**
- Multiple tabs, with unsaved tabs restored on launch.
- Optional auto-save for files.
- Find & replace, line numbers, word wrap, syntax highlighting.
- Automatic or fixed text direction (LTR / RTL), with mixed Arabic and English text.
- Ctrl + mouse wheel to zoom the font.
- Three themes: Light, Dark, Black.
- Arabic and English interface.

**Device and terminal**
- Mirror and control your phone inside the app (scrcpy bundled).
- Several phones at once.
- Screenshot, rotate, Back / Home / Recents, screen off.
- Screen recording, APK install, drag-and-drop file transfer, logcat.
- Wireless connection over Wi-Fi.
- Built-in terminal (cmd or PowerShell) with command completion and highlighted errors.

### Install

1. Download [`KekyNotepad-Setup.exe`](https://github.com/hassanein-al-kafaji/Keky/releases/latest/download/KekyNotepad-Setup.exe) directly, or from the [Releases](https://github.com/hassanein-al-kafaji/Keky/releases) page.
2. Run it and follow the wizard. No .NET or scrcpy installation needed.
3. Optionally tick the option to add `adb` and `scrcpy` to your PATH to use them from any terminal.

> [!IMPORTANT]
> **SmartScreen warning:** on first run Windows may show a blue "Windows protected your PC" window. This happens because the installer is not code-signed (certificates are paid), not because it is harmful. To continue, click **More info**, then **Run anyway**.
> You can verify the file by comparing its hash. Version 1.2:
> `ce6729a58450d1ecc4db39bbdc9c0f8ab15c21f823b090b5bdde068555094c07` (SHA-256)
>
> ```powershell
> Get-FileHash .\KekyNotepad-Setup.exe -Algorithm SHA256
> ```

To use the phone feature, enable **Developer options → USB debugging** on the phone and plug it in.

### Keyboard shortcuts

| Shortcut | Action |
|---|---|
| Ctrl+N / O / S | New / Open / Save |
| Ctrl+Shift+S | Save As |
| Ctrl+W | Close tab |
| Ctrl+Shift+T | Reopen closed tab |
| Ctrl+F / Ctrl+H | Find / Find & replace |
| Ctrl+, | Settings |
| Ctrl+R | Text direction |
| Ctrl++ / Ctrl+- / Ctrl+0 | Font size |
| Ctrl+D | Toggle theme |
| ``Ctrl+` `` | Device and terminal |

### Build from source

Requirements: Windows 10/11 (x64) and the [.NET 8 SDK](https://dotnet.microsoft.com/download). This is for developers only; regular users just need the installer.

```bash
# run for development
dotnet run

# self-contained single-file build (includes .NET)
dotnet publish -p:PublishProfile=Portable

# installer (needs Inno Setup 6)
ISCC Installer\KekyNotepad.iss
```

The phone feature needs the scrcpy files: download [scrcpy v3.3.4](https://github.com/Genymobile/scrcpy/releases) and extract it into `Tools/scrcpy`.

### Contributing

Contributions are welcome: open an [issue](https://github.com/hassanein-al-kafaji/Keky/issues) to report a bug or suggest a feature, or send a pull request. Any contribution you submit is licensed under Apache 2.0 as well.

### License

The source code is open: you may use, modify and distribute Keky Notepad, including commercially, under the [Apache License 2.0](LICENSE). You must keep the license text and copyright notices.

It uses [scrcpy](https://github.com/Genymobile/scrcpy) and adb, both under the Apache License 2.0. Their license texts are in `Tools/licenses`.
