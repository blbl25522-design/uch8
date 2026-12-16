# Ultimate Chicken Horse: 8 Local Players + All 15 Characters + Arabic

Offline couch play for **8 players on one PC**, all **15 characters unlocked** and lined up in the treehouse, plus a **full Arabic translation** of the menus.
No internet, no "More" button, no online lobby needed.

**Download:** [Releases](../../releases/latest) → `UCH8-AllInOne.zip` (everything in one zip)

## Screenshots / صور

| | |
|---|---|
| ![15 characters, 3 per plank, 8 join boxes](docs/img/treehouse-15-characters.png) | ![Arabic main menu](docs/img/arabic-menu.png) |
| All 15 characters, 3 per plank, 8 colour boxes / كل الشخصيات الـ15، 3 على كل خشبة | Full Arabic menus / القوائم بالعربي |
| ![8-row scoreboard](docs/img/scoreboard-8-players.png) | ![colour halos](docs/img/colour-halos.png) |
| 8-player scoreboard / لوحة نقاط 8 لاعبين | Colour halo per player, even on the same animal / هالة بلون كل لاعب |

---

## بالعربي

مود يخلّي **8 لاعبين يلعبون محلياً على جهاز واحد**، ويفتح **الشخصيات الـ15 كلها**، ومعه **تعريب كامل** لقوائم اللعبة. يشتغل بدون إنترنت.

### التثبيت
1. نزّل `UCH8-AllInOne.zip` من صفحة [Releases](../../releases/latest).
2. فكّه داخل مجلد اللعبة، وهو المجلد اللي فيه `UltimateChickenHorse.exe`.
   في Steam: كلك يمين على اللعبة، ثم إدارة، ثم استعراض الملفات المحلية.
3. شغّل اللعبة واختر **لعب محلي**. كل يد تضغط زر الدخول تنضم، حتى 8 لاعبين.

إذا تبي مود الثمانية بدون تعريب، نزّل `UCH8Local.zip`. وإذا تبي التعريب بروحه، نزّل `UCHArabic.zip` (ويحتاج BepInEx).

### المميزات
- **8 لاعبين محلي بدون إنترنت**. زر اللعب أونلاين مقفول حتى ما تدخل أونلاين بنسخة معدّلة.
- **الشخصيات الـ15 كلها مفتوحة**، وموزّعة 3 على كل خشبة في وسط الشجرة، وكلها يوصلها سهم الكنترولر.
- **8 مربعات "اختر شخصية"** أسفل الشاشة، مربع لكل لاعب بلونه.
- **لون خاص لكل لاعب**: أحمر فاتح، أزرق، أصفر، أخضر، بنفسجي، برتقالي، سماوي، وردي.
- **هالة ملوّنة** حول شخصية كل لاعب داخل المراحل، فإذا اختار اثنين نفس الحيوان تعرف مين مين.
- **أكثر من لاعب يقدر يختار نفس الحيوان.**
- **تعريب كامل**: القوائم، والخيارات، وكتاب القواعد، ولوحة النقاط، وأسماء الشخصيات والمراحل والقطع، والنصائح، والمعدّلات، والإحصائيات، والأزياء. الحروف متصلة واتجاهها من اليمين لليسار.

### ملاحظات مهمة
- **فتح الشخصيات يُحفظ في ملف حفظك.** خذ نسخة من ملف الحفظ إذا تبي، وهو في:
  `%USERPROFILE%\AppData\LocalLow\Clever Endeavour Games\Ultimate Chicken Horse\saveData.uch`
- فتح الشخصيات قد يفتح إنجاز Steam الخاص بفتح الشخصيات.
- للعب أونلاين: احذف مجلد `BepInEx\plugins\UCH8Local` أو انقله لمكان ثاني.
- لا تركّب مود Even More Players معه.
- الإعدادات في `BepInEx\config\UCH8Local.cfg`: عدد اللاعبين، والهالة، وفتح الشخصيات، وطريقة ترتيبها.
- تقدر تعدّل أي ترجمة بنفسك من ملف `BepInEx\plugins\UCHArabic\uch_ar.txt`.

### الإزالة
احذف المجلدين `BepInEx\plugins\UCH8Local` و`BepInEx\plugins\UCHArabic`.
ولإزالة BepInEx كلياً احذف `winhttp.dll` و`doorstop_config.ini` ومجلد `BepInEx`.

---

## English

### Install
1. Download `UCH8-AllInOne.zip` from [Releases](../../releases/latest).
2. Extract it into the game folder, the one with `UltimateChickenHorse.exe`.
   In Steam: right-click the game, then Manage, then Browse local files.
3. Start the game and choose **Play Local**. Every pad that presses join gets in, up to 8.

Other downloads:
- `UCH8Local.zip`: the 8 players and unlock mod only, with BepInEx.
- `UCHArabic.zip`: the Arabic translation only. It needs BepInEx.

### Features
- **8 local players, fully offline.** The Play Online button is locked so you can't join online lobbies with a modded game.
- **All 15 characters unlocked**, 3 per empty plank in the middle of the tree, all reachable with a controller cursor.
- **8 "Choose Character" boxes**, one per player, in that player's colour.
- **A colour per player**: salmon, blue, yellow, green, purple, orange, cyan, pink.
- **A colour halo** around each player's character in levels, so two players on the same animal are easy to tell apart.
- **Several players can pick the same animal.**
- **Full Arabic translation** with proper letter joining, right-to-left layout and word wrapping. It covers about 1100 strings: menus, options, rule book, scoreboard, characters, levels, blocks, tips, modifiers, stats and outfits.

### Notes
- **Unlocking characters is written into your save file**, at `%USERPROFILE%\AppData\LocalLow\Clever Endeavour Games\Ultimate Chicken Horse\saveData.uch`. Back it up first if you care. It may also award the Steam achievement for unlocking characters.
- To play online, remove or move `BepInEx\plugins\UCH8Local` first.
- Don't install it together with Even More Players.
- The config is `BepInEx\config\UCH8Local.cfg`. It has these settings:
  - `PlayerLimit` (4-8);
  - `[Halo] Enabled / Width / Mode`;
  - `[Lobby] UnlockAllCharacters / LineUpCharacters / LineUpOnPlanks / JoinBoxScale`.
- Translations live in `BepInEx\plugins\UCHArabic\uch_ar.txt`, one `key<TAB>text` per line. Lines starting with `@` replace literal English text.

### Status
- Self-tested in game with an automated test:
  - 8 players joined, including duplicate animals;
  - 4 full rounds on The Farm (party box, build and run phases);
  - an 8-row scoreboard and points for players 5-8.
- Not yet tested with 8 real controllers. Feedback welcome in Issues.

### Build from source
.NET SDK, then `dotnet build -c Release` in `UCH8Local/` or `UCHArabic/`. `GamePath` in the `.csproj` has to point to your game folder. The build copies the dll into the game's `BepInEx\plugins`.

### Credits
- 8-player patches are based on **Even More Players** by batram, which is public domain (see `UCH8Local/LICENSE-EvenMorePlayers.txt`).
- [BepInEx](https://github.com/BepInEx/BepInEx) and [HarmonyX](https://github.com/BepInEx/HarmonyX).
- Ultimate Chicken Horse is by Clever Endeavour Games. This is a fan mod and is not affiliated with them. No game files are included.
- Built with the help of AI (Claude).
