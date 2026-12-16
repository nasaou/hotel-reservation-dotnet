<p align="center"><a href="README.md">English</a> | <a href="README.fr.md">Français</a> | <a href="README.ar.md">العربية</a> | <a href="README.darija.md">الدارجة</a></p>

<div dir="rtl">

<p align="center"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/hero-dark.svg"><img alt="نظام حجز فندقي: WPF و MVC فوق نواة مشتركة" src="docs/images/hero.svg" width="100%"></picture></p>

# نظام حجز الفنادق (Mini-Projet DotNet 2026/27)

يحتاج الفندق إلى برنامجين يتشاركان نفس "العقل": **لوحة إدارة مكتبية** للموظفين (WPF) و**موقع ويب** للزبائن (ASP.NET Core MVC). كلاهما يعرض الشاشات فقط. أما العمل الحقيقي (قواعد الحجز، الدفع، ملف PDF، البريد الإلكتروني، التقارير) فيوجد في مكتبة واحدة مشتركة، فتُكتب القاعدة مرة واحدة وتعمل في كل مكان.

**في جملة واحدة:** الزبائن يحجزون الغرف عبر الموقع، والموظفون يديرون كل شيء من التطبيق المكتبي، والاثنان يستعملان نفس المنطق المهني.

## ماذا يفعل المشروع

| للزبائن (الموقع) | للموظفين (لوحة WPF) |
|---|---|
| إنشاء حساب وتسجيل الدخول | الدخول كموظف |
| البحث عن غرف شاغرة في تواريخ محددة | لوحة قيادة: الإشغال، الوصول، المغادرة، الإيرادات، التنبيهات |
| حجز غرفة وتلقي بريد تأكيد | الحجوزات: بحث، تصفية، ترتيب، صفحات، تسجيل الوصول والمغادرة، الإلغاء |
| تحميل قسيمة PDF برمز QR | تسجيل الدفعات (لا تتجاوز الرصيد المتبقي أبدا) |
| عرض "حجوزاتي" | الغرف وأنواعها، وإخراج غرفة من الخدمة |
| | الزبائن والموظفون: إضافة وتعديل وحذف |
| | استيراد أنواع الغرف من CSV وتصدير الحجوزات إلى CSV وExcel |

## كيف نظّمنا الشيفرة (Clean Architecture)

<p align="center"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/architecture-dark.svg"><img alt="طبقات البنية النظيفة لمشروع الفندق" src="docs/images/architecture.svg" width="100%"></picture></p>

تخيّل بصلة. **المركز** (Domain) يحوي القواعد المهنية الصافية ولا يعرف شيئا عن قواعد البيانات أو الشاشات. حوله طبقة **Application** التي تصف حالات الاستعمال ("احجز غرفة"، "سجّل دفعة") وتسرد ما تحتاجه من الخارج على شكل **منافذ** (واجهات مثل `IEmailSender`). وطبقة **Infrastructure** توصل أدوات حقيقية بهذه المنافذ: SQLite عبر EF Core، وQuestPDF لملفات PDF، وQRCoder لرموز QR، وClosedXML لـ Excel، وملف سجل أو SMTP للبريد. أما الشاشتان (**Hotel.Web** و**Hotel.Wpf**) فهما في الخارج وتستدعيان حالات الاستعمال فقط.

القاعدة: **الأسهم تتجه نحو الداخل فقط**. بفضل ذلك يمكن تغيير SQLite أو مكتبة PDF دون لمس أي قاعدة مهنية، ويمكن اختبار كل قاعدة دون شاشة ولا قاعدة بيانات.

| المشروع | الدور |
|---|---|
| `Hotel.Domain` | الكيانات (Client, Room, RoomType, Reservation, Payment, AppUser) و`StayRules` (التداخل، الليالي، السعر) |
| `Hotel.Application` | الخدمات: Booking, ClientAccount, Staff, ClientAdmin, Catalog, ReservationAdmin, Dashboard, DataExchange، مع المنافذ |
| `Hotel.Infrastructure` | EF Core + SQLite، تشفير كلمات السر PBKDF2، قسيمة QuestPDF + QRCoder، ClosedXML، البريد (سجل أو SMTP)، وربط `AddHotel(...)` |
| `Hotel.Web` | واجهة MVC للزبائن، مصادقة بالكوكيز، Bootstrap |
| `Hotel.Wpf` | لوحة WPF للموظفين، MVVM، واجهات خفيفة |
| `Hotel.Tests` | اختبارات xUnit على قاعدة SQLite في الذاكرة |

### مبادئ SOLID بكلمات بسيطة

- **S (مهمة واحدة):** خدمة واحدة لكل مجال مهني. المتحكمات ونماذج العرض تترجم فقط بين الشاشة والخدمة.
- **O (التوسعة دون تعديل):** قناة بريد جديدة هي صنف جديد خلف `IEmailSender`. هكذا أضفنا SMTP.
- **L وI (واجهات صغيرة وصادقة):** منافذ صغيرة مثل `IClock` و`IPasswordHasher` ليتصرف البديل الاختباري مثل الحقيقي.
- **D (الاعتماد على التجريد):** طبقة Application تعرّف الواجهات وInfrastructure تنفذها، وكل تطبيق يربطها مرة واحدة عند الإقلاع.

## حجز واحد خطوة بخطوة

<p align="center"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/booking-dark.svg"><img alt="مسار الحجز من الزبون إلى بريد التأكيد وقسيمة PDF" src="docs/images/booking.svg" width="100%"></picture></p>

1. يختار الزبون التواريخ فيرى الغرف الشاغرة فعلا فقط.
2. `StayRules` يتحقق من عدم وجود حجز متداخل (يوم المغادرة متاح للنزيل التالي) ويحسب الليالي x السعر.
3. يُحفظ الحجز في معاملة واحدة. إذا فشل أي شيء لا يُحفظ شيء.
4. يُرسل بريد التأكيد بشكل غير متزامن فلا تنتظره الصفحة.
5. تُنشأ قسيمة PDF برمز QR يحمل رمز الحجز.
6. صاحب الحجز فقط يستطيع تحميل القسيمة.

## قواعد حالة الحجز

<p align="center"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/statuses-dark.svg"><img alt="الانتقالات المسموحة بين حالات الحجز" src="docs/images/statuses.svg" width="100%"></picture></p>

الحجز يتقدم للأمام فقط: Pending ثم Confirmed ثم CheckedIn ثم CheckedOut. ولا يمكن إلغاؤه إلا قبل تسجيل الوصول. الشيفرة ترفض أي انتقال آخر، ولا يمكن لدفعة أن تتجاوز الرصيد المتبقي.

## الجودة

<p align="center"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/tests-dark.svg"><img alt="عدد الاختبارات في كل مرحلة: 9، 11، 22، 24، 26، 32" src="docs/images/tests.svg" width="100%"></picture></p>

ينجح 32 اختبارا آليا. تغطي التداخل والحجز والقسيمة ورمز QR (الرمز يُفك إلى رمز الحجز) والوصول الخاص بصاحب الحجز والموظفين والكتالوج والدفعات والحالات والبحث والترتيب والترقيم والتنبيهات وتصدير CSV وExcel واستيراد CSV وفشل SMTP. الأمان الأساسي: كلمات سر مشفرة بملح (PBKDF2)، ورموز مضادة للتزوير، وقسائم لصاحبها فقط، وتصدير CSV يعطل صيغ الجداول.

## طريقة التشغيل (خطوات بسيطة)

1. ثبّت **.NET 10 SDK** (https://dotnet.microsoft.com/download). تحقق بالأمر `dotnet --version`.
2. افتح الطرفية داخل مجلد المشروع (الذي يحوي `HotelApp.slnx`). في VS Code: File ثم Open Folder ثم Terminal ثم New Terminal.
3. نفّذ الأوامر أدناه واحدا واحدا. الموقع وتطبيق WPF برنامجان منفصلان: أوقف أحدهما (Ctrl+C) قبل تشغيل الآخر في نفس الطرفية، أو افتح طرفية ثانية.
4. افتح http://localhost:5077 في المتصفح لرؤية الموقع. تفتح نافذة WPF تلقائيا (ويندوز فقط؛ على لينكس أو ماك يعمل الموقع والاختبارات فقط).

```
dotnet test                                  # 34 tests should pass
dotnet run --project src/Hotel.Web           # front office: http://localhost:5077
dotnet run --project src/Hotel.Wpf           # back office window (Windows only)
```

حساب الموظف التجريبي لتطبيق WPF: `admin@hotel.local` / `Admin12345` (غيّره من تبويب Employees). الزبائن يسجلون أنفسهم في الموقع.

عند أول تشغيل تُنشأ قاعدة البيانات وغرف تجريبية. البيانات والسجلات:
- الويب: `src/Hotel.Web/App_Data/` (`hotel.db` و`logs/emails.log` و`logs/app.log`)
- WPF: `%LocalAppData%\HotelApp\` (`hotel.db` و`emails.log` و`app.log`). عيّن `HOTEL_DATA_DIR` لاستعمال مجلد آخر.

يستعمل التطبيقان قاعدتين منفصلتين افتراضيا. لجعلهما يتشاركان قاعدة واحدة وجّههما إلى نفس المجلد.

**بريد حقيقي (اختياري).** افتراضيا تُكتب رسائل التأكيد في `emails.log`. لإرسالها فعلا عيّن متغيرات البيئة التالية قبل التشغيل: `HOTEL_SMTP_HOST`, `HOTEL_SMTP_PORT` (587), `HOTEL_SMTP_USER`, `HOTEL_SMTP_PASSWORD`, `HOTEL_SMTP_FROM`, `HOTEL_SMTP_SSL` (`false` to turn off SSL). الإرسال الفاشل يُسجل ولا يعطل الحجز أبدا.

**PostgreSQL بدلا من SQLite (اختياري).** يمكن تبديل مزوّد قاعدة البيانات بالإعدادات فقط، دون تغيير أي سطر من الشيفرة. أسهل عرض هو Docker (ملف compose مرفق: PostgreSQL و Mailpit، خادم SMTP وهمي مع بريد وارد عبر الويب):

```
docker compose up -d                     # starts PostgreSQL (localhost:5432) and Mailpit (fake SMTP)
docker compose down                      # stops the stack
```

ثم شغّل الموقع عليهما (سطر واحد):

```
HOTEL_DB_PROVIDER=postgres HOTEL_SMTP_HOST=localhost HOTEL_SMTP_PORT=1025 HOTEL_SMTP_SSL=false dotnet run --project src/Hotel.Web
```

يلتقط Mailpit كل رسالة يرسلها التطبيق: افتح http://localhost:8025 لرؤية البريد الوارد. ويغيّر `HOTEL_DB_CONNECTION` سلسلة الاتصال الافتراضية `Host=localhost;Port=5432;Database=hotel;Username=hotel;Password=hotel`.

**Resend بدلا من SMTP (اختياري).** يبقى SMTP هو المرسل الحقيقي الافتراضي. واجهة Resend البرمجية (https://resend.com) متوفرة كمحوّل ثان: عيّن `HOTEL_EMAIL_PROVIDER=resend` وضع المفتاح في `RESEND_API_KEY` (متغير بيئة فقط، أبدا في الشيفرة أو الملفات؛ `HOTEL_RESEND_FROM` يحدد المرسل). بدون مفتاح، يرجع التطبيق إلى ملف السجل.


## العرض التقديمي

يوجد عرض تقديمي متحرك حول البنية في المجلد [`presentation/`](presentation/): افتح الملف `Hotel_ISGI_Azli_Deck.html` في أي متصفح (يعمل بدون إنترنت، الأسهم للتنقل، F لملء الشاشة). توجد نسخة PDF بجانبه.

## ملاحظات صريحة

- كُتبت نوافذ WPF وتمت ترجمتها على لينكس، ومنطق كل زر مُختبر، لكن النوافذ لم تُفتح بعد على ويندوز. توقع تعديلات بسيطة في التصميم عند أول تشغيل.
- لا يوجد ترتيب حسب السعر لأن SQLite لا يرتب الأعداد العشرية في SQL.
- الزبون الذي ينشئه الموظف لا يستطيع الدخول قبل أن يسجل نفسه في الموقع.
- الرسوم المتحركة تُولَّد بواسطة `docs/images/build-readme-art.py` (بايثون 3 فقط).

</div>
