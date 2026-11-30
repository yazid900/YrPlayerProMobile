# Yr Player Pro (iOS)

نسخة iOS من Yr Player Pro (MAUI).

## متطلبات البناء
- .NET 10 SDK + workload ios
- macOS + Xcode (لبناء/توقيع IPA) أو Visual Studio على Windows مع Mac Build Host

## البناء
```bash
dotnet build -f net10.0-ios
dotnet publish -f net10.0-ios -c Release -r ios-arm64
```

## ملاحظات
- تم تفعيل ATS (NSAllowsArbitraryLoads) لتشغيل بث HTTP.
- ScreenService لا يفعل شيئاً على iOS (يمكن إضافة قفل اتجاه لاحقاً).

## 📱 تثبيت على iPhone بدون Mac (عبر GitHub Actions)
1. أنشئ مستودعاً (repository) على GitHub (حساب مجاني).
2. ارفع محتويات مجلد YrPlayerProMobile (بما في ذلك .github/workflows/ios-build.yml).
3. في GitHub: Actions → "Build iOS IPA" → Run workflow.
4. بعد انتهاء البناء: Artifacts → YrPlayerPro-unsigned-ipa → نزّل ملف .ipa.
5. ثبّت على iPhone (جهاز صديقك) باستخدام Sideloadly (Windows، مجاني):
   - نزّل Sideloadly على Windows.
   - وصّل iPhone بـ USB، افتح Sideloadly، اسحب ملف .ipa.
   - سجّل دخول بـ Apple ID (مجاني) → Start.
   - على iPhone: الإعدادات → عام → VPN وإدارة الأجهزة → Trust.
   - ملاحظة: توقيع مجاني ينتهي بعد 7 أيام؛ أعد التثبيت (أو استخدم AltStore لتجديد تلقائي).