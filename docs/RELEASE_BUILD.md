# Сборка для Google Play

Обновлено 2026-12-02.

Игра собирается в Android App Bundle (`.aab`), подписанный **ключом загрузки** (upload key). Google Play хранит у себя отдельный ключ подписи приложения (Play App Signing) и переподписывает им сборку. Поэтому файл ключа загрузки нужен только для того, чтобы Google узнавал сборки как твои.

## 1. Ключ загрузки (один раз)

Создаёт Наташа: пароль от ключа вводит только она, ИИ его не видит и не набирает.

1. Unity: **Edit → Project Settings → Player → Android → Publishing Settings → Keystore Manager**.
2. **Keystore… → Create New → Anywhere**. Файл положить **вне папки проекта**, например `D:\Keys\matchstepik-upload.keystore`. В git он не попадёт ни в каком случае: `*.keystore` и `*.jks` уже стоят в `.gitignore`. Но держать его вне репозитория надёжнее.
3. Пароль хранилища: длинный, записать в менеджер паролей.
4. **New Key Values**: Alias `upload`, свой пароль (можно тот же), Validity 50 лет, в полях имени — «Nataliya Kozulina» или «Altyn Click», страна `KZ`.
5. **Add Key**. В Publishing Settings включить **Custom Keystore**, выбрать файл и alias `upload`.
6. Сделать копию файла ключа (флешка или облако) и сохранить пароли. Если ключ загрузки потеряется, Google Play разрешает сбросить его через поддержку, потому что ключ приложения хранится у Google. Но это занимает время.

Путь к файлу и alias Unity сохраняет в проекте. Пароли не сохраняются: после перезапуска Unity их нужно ввести снова в тех же Publishing Settings. Можно задать их один раз в переменных окружения Windows `MATCH_STEPIK_KEYSTORE_PASS` и `MATCH_STEPIK_KEY_PASS`, тогда сборка возьмёт пароли оттуда.

## 2. Сборка

1. Платформа Android (File → Build Profiles → Android).
2. Меню **Build → Android Release AAB (Google Play)**. Окно покажет версию и номер сборки (version code), затем соберёт Addressables и AAB.
3. Готовый файл: `Builds/MatchStepik-<версия>-<номер>.aab`. Папка `Builds/` в git не попадает.
4. После удачной сборки номер сборки сам увеличивается на 1: Google Play не принимает второй файл с тем же номером.

Версия для людей (`0.1.0`) меняется вручную в Player Settings → Version.

Тестовый APK для телефона по-прежнему собирается меню **Build → Android Test APK**: он подписан отладочным ключом и в Google Play не загружается.

## 3. Проверочная сборка

2026-12-02 цепочка проверена сборкой с отладочным ключом Unity (`AndroidReleaseBuild.Build(true)`). Результат: без ошибок, 11 минут на первую сборку, файл 53 МБ. Внутри: код IL2CPP arm64 28 МБ, данные игры 15 МБ, Addressables 7 МБ. В манифесте package `com.altynclick.yurtmatch`, разрешения `INTERNET` и `VIBRATE`. Такую сборку Google Play не примет: нужна подпись ключом загрузки.

## 4. Что уже настроено

- Package name `com.altynclick.yurtmatch`. Это имя навсегда: после первой загрузки в Google Play его нельзя сменить.
- IL2CPP, ARM64. Это требование Google Play к 64-битным сборкам.
- Min SDK 25 (Android 7.1). Target SDK «самый новый установленный». Требование Google Play к target API растёт каждый год, при загрузке Play Console скажет, если версия устарела.
- Аналитика, реклама, покупки и отчёты о сбоях Unity выключены (`ProjectSettings/UnityConnectSettings.asset`).
