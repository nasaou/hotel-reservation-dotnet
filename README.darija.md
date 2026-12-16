<p align="center"><a href="README.md">English</a> | <a href="README.fr.md">Français</a> | <a href="README.ar.md">العربية</a> | <a href="README.darija.md">الدارجة</a></p>

<div dir="rtl">

<p align="center"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/hero-dark.svg"><img alt="نظام ديال حجز الفنادق: WPF و MVC فوق نواة مشتركة" src="docs/images/hero.svg" width="100%"></picture></p>

# نظام حجز الفنادق (Mini-Projet DotNet 2026/27)

الفندق محتاج جوج برامج كيتقاسمو نفس "العقل": **لوحة تسيير فالكمبيوتر** للموظفين (WPF) و**موقع ويب** للكليان (ASP.NET Core MVC). جوج كيعرضو غير الشاشات. الخدمة الحقيقية (قواعد الحجز، الأداء، PDF، الإيميل، التقارير) كاينة فمكتبة وحدة مشتركة، يعني القاعدة كتكتب مرة وحدة وكتخدم فكلشي.

**فجملة وحدة:** الكليان كيحجزو الغرف من الموقع، الموظفين كيسيرو كلشي من التطبيق ديال الكمبيوتر، والجوج كيخدمو بنفس المنطق.

## شنو كيدير المشروع

| للكليان (الموقع) | للموظفين (لوحة WPF) |
|---|---|
| دير حساب وسجل الدخول | دخل كموظف |
| قلب على الغرف الفارغة فتواريخ معينة | لوحة قيادة: الامتلاء، الوصول، المغادرة، المداخيل، التنبيهات |
| حجز غرفة وتوصل بإيميل ديال التأكيد | الحجوزات: بحث، فلترة، ترتيب، صفحات، check-in، check-out، إلغاء |
| نزّل قسيمة PDF فيها QR code | سجل الأداءات (عمرها ما تفوت الباقي) |
| شوف "الحجوزات ديالي" | الغرف وأنواعها، وإخراج غرفة من الخدمة |
| | الكليان والموظفين: زيد، بدل، مسح |
| | استيراد أنواع الغرف من CSV وتصدير الحجوزات ل CSV و Excel |

## كيفاش نظمنا الكود (Clean Architecture)

<p align="center"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/architecture-dark.svg"><img alt="طبقات Clean Architecture ديال مشروع الفندق" src="docs/images/architecture.svg" width="100%"></picture></p>

تخيل بصلة. **الوسط** (Domain) فيه قواعد الخدمة الصافية وما كيعرف والو على قواعد البيانات ولا الشاشات. حواليه طبقة **Application** اللي كتوصف الحالات (حجز غرفة، تسجيل أداء) وكتعطي اللائحة ديال اللي محتاجة من برا على شكل **منافذ** (واجهات بحال `IEmailSender`). وطبقة **Infrastructure** كتوصل الأدوات الحقيقية بهاد المنافذ: SQLite بواسطة EF Core، QuestPDF للـ PDF، QRCoder للـ QR، ClosedXML للـ Excel، وملف log ولا SMTP للإيميل. الشاشتين (**Hotel.Web** و**Hotel.Wpf**) فبرا وكيعيطو غير للحالات.

القاعدة: **السهام كتمشي غير للداخل**. حيت هكا، تقدر تبدل SQLite ولا مكتبة PDF بلا ما تلمس حتى قاعدة من قواعد الخدمة، وكل قاعدة كتختبر بلا شاشة وبلا قاعدة بيانات.

| المشروع | الدور |
|---|---|
| `Hotel.Domain` | الكيانات (Client, Room, RoomType, Reservation, Payment, AppUser) و`StayRules` (التداخل، الليالي، الثمن) |
| `Hotel.Application` | الخدمات: Booking, ClientAccount, Staff, ClientAdmin, Catalog, ReservationAdmin, Dashboard, DataExchange، مع المنافذ |
| `Hotel.Infrastructure` | EF Core + SQLite، تشفير الباسوورد PBKDF2، قسيمة QuestPDF + QRCoder، ClosedXML، الإيميل (log ولا SMTP)، وربط `AddHotel(...)` |
| `Hotel.Web` | واجهة MVC للكليان، مصادقة بالكوكيز، Bootstrap |
| `Hotel.Wpf` | لوحة WPF للموظفين، MVVM، واجهات خفيفة |
| `Hotel.Tests` | اختبارات xUnit على SQLite فالذاكرة |

### SOLID بكلمات بسيطة

- **S (خدمة وحدة):** سيرفيس وحدة لكل مجال. الكونترولرز وال view models كيترجمو غير بين الشاشة والسيرفيس.
- **O (زيد بلا ما تبدل):** قناة إيميل جديدة هي كلاس جديد وراء `IEmailSender`. هكا زدنا SMTP.
- **L و I (واجهات صغيرة وصادقة):** منافذ صغار بحال `IClock` و`IPasswordHasher` باش البديل ديال الاختبار يتصرف بحال الحقيقي.
- **D (اعتمد على التجريد):** Application كتعرف الواجهات وInfrastructure كتنفذها، وكل تطبيق كيربطهم مرة وحدة فاللول.

## حجز واحد خطوة بخطوة

<p align="center"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/booking-dark.svg"><img alt="مسار الحجز من الكليان حتى إيميل التأكيد وقسيمة PDF" src="docs/images/booking.svg" width="100%"></picture></p>

1. الكليان كيختار التواريخ وكيشوف غير الغرف الفارغة بصح.
2. `StayRules` كيتأكد باللي ما كاين حتى حجز متداخل (نهار المغادرة خاوي للنزيل اللي موراه) وكيحسب الليالي x الثمن.
3. الحجز كيتسجل فمعاملة وحدة. إلا وقع شي مشكل، والو ما كيتسجل.
4. إيميل التأكيد كيتصيفط بشكل غير متزامن، الصفحة ما كتسناهش.
5. كتتصاوب قسيمة PDF فيها QR فيه كود الحجز.
6. غير مول الحجز اللي يقدر ينزل القسيمة.

## قواعد حالة الحجز

<p align="center"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/statuses-dark.svg"><img alt="الانتقالات المسموحة بين حالات الحجز" src="docs/images/statuses.svg" width="100%"></picture></p>

الحجز كيتقدم غير للقدام: Pending ثم Confirmed ثم CheckedIn ثم CheckedOut. وما كيتلغاش غير قبل check-in. الكود كيرفض أي انتقال آخر، والأداء عمرو ما يفوت الباقي.

## الجودة

<p align="center"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/tests-dark.svg"><img alt="عدد الاختبارات فكل مرحلة: 9، 11، 22، 24، 26، 32" src="docs/images/tests.svg" width="100%"></picture></p>

32 اختبار أوتوماتيكي كيدوزو. كيغطيو التداخل والحجز والقسيمة وال QR (كيتفك لكود الحجز) والوصول ديال مول الحجز فقط والموظفين والكتالوج والأداءات والحالات والبحث والترتيب والصفحات والتنبيهات وتصدير CSV و Excel واستيراد CSV وفشل SMTP. الأمان الأساسي: باسوورد مشفر بملح (PBKDF2)، توكن ضد التزوير، قسائم لمولها فقط، وتصدير CSV كيعطل صيغ الجداول.

## كيفاش تشغلو (خطوات بسيطة)

1. ثبت **.NET 10 SDK** (https://dotnet.microsoft.com/download). تأكد بالأمر `dotnet --version`.
2. حل terminal فداخل دوسي المشروع (اللي فيه `HotelApp.slnx`). فـ VS Code: File ثم Open Folder ثم Terminal ثم New Terminal.
3. دير الأوامر لتحت وحدة وحدة. الموقع و WPF جوج برامج منفصلين: وقف واحد (Ctrl+C) قبل ما تشغل الآخر فنفس terminal، ولا حل terminal ثاني.
4. حل http://localhost:5077 فالمتصفح باش تشوف الموقع. نافذة WPF كتحل بوحدها (ويندوز غير؛ فلينكس ولا ماك كيخدمو غير الموقع والاختبارات).

```
dotnet test                                  # 34 tests should pass
dotnet run --project src/Hotel.Web           # front office: http://localhost:5077
dotnet run --project src/Hotel.Wpf           # back office window (Windows only)
```

حساب الموظف التجريبي ل WPF: `admin@hotel.local` / `Admin12345` (بدلو من تبويب Employees). الكليان كيسجلو راسهم فالموقع.

فأول تشغيل كتتصاوب قاعدة البيانات وغرف تجريبية. الداتا والlogs:
- الويب: `src/Hotel.Web/App_Data/` (`hotel.db` و`logs/emails.log` و`logs/app.log`)
- WPF: `%LocalAppData%\HotelApp\` (`hotel.db` و`emails.log` و`app.log`). حط `HOTEL_DATA_DIR` باش تستعمل دوسي آخر.

التطبيقين كيستعملو جوج قواعد بيانات منفصلة بالافتراض. باش يتقاسمو وحدة، وجههم لنفس الدوسي.

**إيميلات حقيقية (اختياري).** بالافتراض إيميلات التأكيد كتكتب فـ `emails.log`. باش تتصيفط بصح، حط هاد المتغيرات قبل التشغيل: `HOTEL_SMTP_HOST`, `HOTEL_SMTP_PORT` (587), `HOTEL_SMTP_USER`, `HOTEL_SMTP_PASSWORD`, `HOTEL_SMTP_FROM`, `HOTEL_SMTP_SSL` (`false` to turn off SSL). الإرسال اللي يفشل كيتسجل وعمرو ما كيوقف الحجز.

**PostgreSQL بلاصة SQLite (اختياري).** تقدر تبدل مزود قاعدة البيانات غير بالإعدادات، بلا ما تبدل حتى سطر فالكود. أسهل ديمو هو Docker (ملف compose موجود: PostgreSQL و Mailpit، سيرفر SMTP وهمي فيه بوابة ويب باش تشوف الإيميلات):

```
docker compose up -d                     # starts PostgreSQL (localhost:5432) and Mailpit (fake SMTP)
docker compose down                      # stops the stack
```

ومبعد شغل السيت عليهم (سطر واحد):

```
HOTEL_DB_PROVIDER=postgres HOTEL_SMTP_HOST=localhost HOTEL_SMTP_PORT=1025 HOTEL_SMTP_SSL=false dotnet run --project src/Hotel.Web
```

Mailpit كيشد كل إيميل كيصيفطو التطبيق: حل http://localhost:8025 باش تشوف البريد. `HOTEL_DB_CONNECTION` كتبدل سلسلة الاتصال الافتراضية `Host=localhost;Port=5432;Database=hotel;Username=hotel;Password=hotel`.

**Resend بلاصة SMTP (اختياري).** SMTP هو المرسل الحقيقي الافتراضي. API ديال Resend (https://resend.com) موجودة كأدابتور ثاني: دير `HOTEL_EMAIL_PROVIDER=resend` وحط المفتاح ف `RESEND_API_KEY` (متغير بيئة بوحدو، أبدا فالكود ولا فشي ملف؛ `HOTEL_RESEND_FROM` كيحدد المرسل). إلا ما كانش المفتاح، كيرجع التطبيق لملف اللوغ.


## العرض التقديمي

كاين عرض تقديمي متحرك على الـarchitecture فالدوسي [`presentation/`](presentation/): حل الملف `Hotel_ISGI_Azli_Deck.html` فأي متصفح (كيخدم بلا إنترنت، الأسهم باش تنتقل، F للشاشة الكاملة). كاين حتى نسخة PDF حداه.

## ملاحظات بصراحة

- نوافذ WPF تكتبو وتترجمو على لينكس، ومنطق كل زر مختبر، ولكن النوافذ ما تفتحاتش حتى لهاد الساعة على ويندوز. توقع تعديلات صغار فالتصميم فأول تشغيل.
- ما كاينش الترتيب بالثمن حيت SQLite ما كيرتبش الأرقام العشرية فـ SQL.
- الكليان اللي كيصاوبو الموظف ما يقدرش يدخل حتى يسجل راسو فالموقع.
- الرسوم المتحركة كيتصاوبو بـ `docs/images/build-readme-art.py` (Python 3 غير).

</div>
