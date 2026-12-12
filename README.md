# SoccerGame

Et fodboldspil til Android (8 år og op), bygget i Unity. Man følger sin egen spiller i en karriere og spiller kampenes afgørende øjeblikke ved at træffe valg og swipe for at skyde og redde.

Design og user stories: se design-dokumentet i projektet på claude.ai.

## Status

**Trin 1-2: swipe-prototype.** Ét straffespark-felt med bold, mål og keeper:

- **Skyd:** swipe fra bolden mod målet. Der hvor swipet slutter, er det sted du sigter. Swipe hurtigt for kraft, og lav en bue for at skrue bolden rundt om keeperen.
- **Red:** tryk på "Prøv som keeper". Swipe eller tryk der, hvor du tror, bolden går hen.
- Dansk og engelsk (knappen øverst til venstre). Alle tekster ligger i `Assets/_Game/Resources/Localization/strings.csv`. Et nyt sprog er bare en ny kolonne.

**Stadion og bane (gratis, lavet i kode):** hel bane med alle linjer og hjørneflag, mål med net der bugter sig ved mål, fire tribuner med ca. 4.000 tilskuere der hopper, når der bliver scoret, reklamebander, lysmaster, himmel, dis og efterbehandling (glød, farver, vignet).

Alt er bygget af simple figurer, når spillet starter. De enkelte dele kan senere skiftes ud med rigtige 3D-modeller (fx en købt stadion-pakke) uden at ændre spillogikken.

**Trin 3: kampe som højdepunkter.** Man vælger sin spillers position, og en kamp består så af fire afgørende øjeblikke, der passer til positionen. Resten af kampen spilles "uden for skærmen", og til sidst får man en karakter fra 1 til 10.

- **Angriber:** bolden lige uden for feltet. Tryk på banen for at løbe med bolden. Swipe mod en medspiller for at aflevere (han spiller den tilbage, eller skyder selv, hvis han er fri i feltet). Swipe mod målet for at skyde. Forsvarerne presser og tager bolden, hvis de når helt hen til dig, så du skal vælge i tide.
- **Midtbane:** starter dybere og skal spille sig frem med afleveringer og stikninger (swipe ud foran en medspiller). Halvdelen af højdepunkterne er chancer som angriberens.
- **Målmand:** en angriber bryder igennem og skyder fra en vinkel. Tryk eller swipe der, hvor du tror, bolden går hen.
- **Forsvar:** kommer snart (tacklinger med gule og røde kort).
- Spillerne i kampene er de samme figurer som i introen: du ligner den spiller, du har lavet, medspillerne har din trøje, og modstanderne en anden. Alle løber med arme og ben, og når du scorer, spiller din jubelscene.
- Modstanderne har opfundne navne. Rigtige klubber, ligaer og logoer er varemærker, så spillet bruger kun fiktive.

## Opsætning (første gang)

### 1. Installer Unity
1. Hent **Unity Hub** fra [unity.com/download](https://unity.com/download) og log ind med en gratis Unity-konto. Vælg den gratis **Unity Personal**-licens.
2. I Hub: **Installs > Install Editor** og vælg den nyeste **Unity 6 LTS** (6.3 LTS eller nyere).
3. Sæt flueben ved **Android Build Support** og begge underpunkter (**OpenJDK** og **Android SDK & NDK Tools**).

### 2. Installer Git
Hent **Git** fra [git-scm.com](https://git-scm.com/downloads) og kør derefter én gang i en terminal:
```
git lfs install
```

### 3. Opret projektet og hent koden
1. I Unity Hub: **New project**, vælg skabelonen **Universal 3D**, navngiv det `SoccerGame`, og opret det. Luk Unity igen, når det har åbnet første gang.
2. Åbn en terminal i projektmappen (fx `Dokumenter/SoccerGame`) og kør:
```
git init
git remote add origin https://github.com/buhlj/SoccerGame.git
git fetch origin
git checkout -f -B claude/project-thread-6nrlla origin/claude/project-thread-6nrlla
```
Nu ligger koden fra GitHub sammen med Unitys egne filer.

3. Gem Unitys projektfiler på GitHub, så alle arbejder på samme projekt:
```
git add -A
git commit -m "Unity-projekt oprettet med Universal 3D"
git push -u origin claude/project-thread-6nrlla
```

### 4. Prøv prototypen i Unity
1. Åbn projektet i Unity Hub.
2. Menuen **SoccerGame > 1. Indstil projektet til Android**.
3. **File > Build Profiles**, vælg **Android** og tryk **Switch Platform**.
4. Menuen **SoccerGame > 2. Opret prototype-scene**.
5. Tryk **Play**. Brug musen til at swipe.

Tallene for hvordan skud og redninger føles (kraft, skru, keeperens fart osv.) kan justeres live: vælg `PenaltyPrototype` i Hierarchy, mens spillet kører, og ret under **Tuning** i Inspector. Skriv de gode værdier ned, for ændringer i Play-tilstand nulstilles, når man stopper.

### 4b. Prøv kampene
1. Menuen **SoccerGame > 3. Opret kamp-scene**.
2. Tryk **Play**, vælg en position og tryk **Spil!** ved hvert højdepunkt.

Tallene for løb, afleveringer og forsvarere kan justeres live: vælg `MatchSession` i Hierarchy og ret under **Attack Tuning**.

### 5. Prøv på telefon eller tablet
1. På enheden: **Indstillinger > Om telefonen**, tryk 7 gange på **Buildnummer** for at slå udviklerindstillinger til. Slå derefter **USB-fejlfinding** til under **Udviklerindstillinger**.
2. Sæt enheden i computeren med USB og tillad fejlfinding på skærmen.
3. I **File > Build Profiles > Android**: vælg enheden under **Run Device** og tryk **Build and Run**.

Alternativ uden kabel: tryk **Build**, gem `.apk`-filen, kopier den til enheden og åbn den (kræver at installation fra ukendte kilder tillades).

## Mappestruktur

```
Assets/_Game/
  Scripts/Core/       Sprog (Loc) og input (mus og touch)
  Scripts/Gameplay/   Bold-fysik, swipe-skud, keeper, bane, prototypens spil-flow
  Scripts/Match/      Kampen: positioner, kampplan, højdepunkter (angreb, opbygning, redning)
  Scripts/Visuals/    Bane, mål og net, stadion og publikum, lys og efterbehandling
  Scripts/UI/         Skærmtekster og knapper
  Scripts/Editor/     Menuen "SoccerGame" i Unity
  Resources/Localization/strings.csv   Alle tekster (key, da, en, ...)
```

## Karriere-intro: lav din spiller

Spillet starter med en intro, hvor man laver sin egen spiller, som man følger gennem karrieren. Det sker trin for trin på banen i stadionet:

1. **Velkommen**
2. **Navn** (tastaturet kommer frem på tablet/telefon)
3. **Position**: angriber, midtbane, forsvar eller målmand, med en kort forklaring
4. **Udseende**: hudfarve, frisure, hårfarve og højde
5. **Trøje**: trøjefarve, anden farve, mønster (striber, tværstriber, to farver, skråstribe, brystbånd), nummer på ryggen, shorts og strømper
6. **Jubelscene**: knæglid, flyveren, baglæns salto, Siuuu-hoppet, sejrsdans eller hjerte og peg op. Tryk på en for at se den, og publikum jubler med
7. **Klar til karrieren!** Her gemmes spilleren

Spilleren opdateres, mens man vælger. Swipe hen over ham for at dreje ham rundt. Spilleren gemmes på enheden (PlayerPrefs), så man kan rette ham næste gang.

**Prøv den i Unity:** menuen **SoccerGame > 4. Opret spiller-intro-scene**, og tryk **Play**. Scenen lægges først i build-listen, så den er det første, man ser på tabletten. Menuen **SoccerGame > Slet gemt spiller (test)** starter forfra med en ny spiller.

Koden ligger i `Assets/_Game/Scripts/Career/`:
- `PlayerProfile`: spillerens valg, gemmes og hentes
- `PlayerFigure`: bygger spilleren af simple figurer ud fra en profil (kan genbruges til alle spillere i kampene)
- `Celebrations`: jubelscenerne, fx `Celebrations.Play(figur, profil.celebration, () => ...)` efter et mål
- `PlayerCreator`: selve introen og dens knapper

## Grene og automatisk build

| Gren | Hvad sker der ved push |
| --- | --- |
| `main` | Tests, Android-build og en release med `.apk`-filen |
| `development` | Tests, Android-build og en testversion (pre-release) |
| `test` | Kun tests |
| `feature/...` | Ingenting. Nye ting bygges i deres egen feature-gren og flettes ind i `test` |

Opsætningen ligger i `.github/workflows/build.yml` og bruger [GameCI](https://game.ci). Unity Personal er nok.

**Før det virker (én gang):**
1. Unitys projektfiler skal på GitHub: mapperne `Packages` og `ProjectSettings` (se trin 3 ovenfor, men send dem til `main`).
2. Læg tre hemmelige nøgler ind under **Settings > Secrets and variables > Actions > New repository secret**:
   - `UNITY_LICENSE`: hele indholdet af licensfilen `Unity_lic.ulf`. På Windows ligger den i `C:\ProgramData\Unity\Unity_lic.ulf`, når du er logget ind i Unity Hub med Personal-licensen.
   - `UNITY_EMAIL` og `UNITY_PASSWORD`: dit Unity-login.

Den færdige `.apk` findes under **Releases** på GitHub og kan installeres direkte på tabletten. Første build tager typisk 20-30 minutter, senere builds er hurtigere.

