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
git remote add origin https://github.com/buhlj/soccergame.git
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
  Scripts/Visuals/    Bane, mål og net, stadion og publikum, lys og efterbehandling
  Scripts/UI/         Skærmtekster og knapper
  Scripts/Editor/     Menuen "SoccerGame" i Unity
  Resources/Localization/strings.csv   Alle tekster (key, da, en, ...)
```
