# DogeStrap Community Studio

## Русский

1. Откройте **Внешний вид → Темы сообщества → Сохранить конструктор**. Откройте сохранённый HTML в браузере. Можно также скачать [Studio.html](Studio.html). Интернет и подписка не нужны.
2. **Тема**. Укажите название и автора, выберите собственный PNG и два цвета. Используйте тёмный цвет кнопки и светлый акцент. Сохраните .dogetheme и импортируйте в **Внешний вид → Темы сообщества**. Для синхронизации выберите Landscape в настройках акцента и стиля загрузки.
3. **Подборка игр**. Для каждой игры укажите название и число после /games/ в адресе Roblox. Сохраните .dogegames. Импорт находится в **Ярлыки → Подборка игр сообщества**. Выберите игру в меню запуска и нажмите «Играть». Импорт заменяет текущую подборку. Сброс убирает её.
4. Нажмите **Сохранить** в настройках. Отправляйте друзьям только файл дополнения. Экспорт темы включает изображение фона. Перед публикацией проверьте картинку и авторство.

Ручной выбор фона отключает расписание. Темы хранятся в CommunityThemes внутри каталога DogeStrap. Подборка хранится в настройках.

## English

Save the offline creator from **Appearance → Community themes** or download [Studio.html](Studio.html) and open it in a browser. The language button switches between English and Russian.

- **Themes**. Choose a PNG you have permission to share, a dark button color and a bright highlight. Enter a title and optional author. Save the file and use **Appearance → Community themes → Import**. Set both accent and loading screen style to Landscape for synchronized colors and backgrounds.
- **Game collections**. Add a name and the number after /games/ in each Roblox URL. Import the file in **Shortcuts**. A collection replaces the previous one. Click Reset to remove it. Select a game in the launch menu and press Play.
- Click **Save** in DogeStrap. Share only the exported pack. The theme contains the background itself, so inspect the picture before sharing.

## Format v1

Both formats use UTF-8 JSON with case-sensitive field names. Unknown fields are rejected. They do not load executable code.

- [Midnight.dogetheme](Midnight.dogetheme) contains Version 1, Name (1–60 characters), Author (0–60), Button and Highlight as #RRGGBB, and Png as Base64 without a data URL prefix. Maximum 12 MiB including Base64, 4096 × 4096 pixels. Resharing an imported theme preserves its credit.
- [Starter.dogegames](Starter.dogegames) contains Version 1, Name and Games. Each game requires Name and a unique positive integer PlaceId within signed 64-bit range. Limit 30 games, 48 characters per name, 32 KiB per file. Only a numeric ID goes into the Roblox link.
