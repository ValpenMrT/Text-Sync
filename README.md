# Text Sync

Text Sync får en undertext som inte går i takt med filmen, till exempel en svensk SRT, att gå i takt. Programmet jämför den med en undertext på ett annat språk som redan går i takt, eller med filmens ljud.

## Snabbstart

### Om Windows blockerar programmet
- Står det "Windows skyddade datorn": klicka **Mer information** och sedan **Kör ändå**.
- Står det att "Smart App Control" blockerade programmet: då går det tyvärr inte att köra på den datorn, eftersom programmet inte är signerat.

### Så här gör du
1. Starta Text Sync-programmet. Första gången frågar det om det ska installeras: klicka **Installera** och svara **Ja** när Windows frågar, så kan det sedan uppdatera sig med ett klick. Dra in filmen och den svenska SRT-filen i fönstret.
2. Klicka **Synka**. Står det **✔ Bra** ovanför listan gick det bra. Titta ändå på några rader: den engelska texten bredvid ska betyda samma sak som den svenska. Klicka på **▶** på en rad för att se och höra stället i filmen.
3. Klicka **Spara SRT…**. Filen sparas som `Filmnamn.sv.srt` bredvid filmen, så hittar VLC, Plex och Kodi den automatiskt.

Filmens engelska text får också vara bildbaserad (från Blu-ray eller dvd). Har filmen ingen engelsk text alls kan Text Sync synka mot filmens ljud i stället. Första gången frågar programmet om det får hämta gratisverktyg som behövs för det. Utan NVIDIA-grafikkort tar det längre tid.

En hel säsong: klicka **Hel säsong…** och dra in mappen. Blir det inte bra tar **Återställ…** bort det som sparades.

Text Sync skriver aldrig över en fil. Finns `Filmnamn.sv.srt` redan sparas den synkade texten som `Filmnamn.synkad.sv.srt`.

### Vad datorn behöver
| | Krav | Rekommenderas för synk mot filmens ljud |
|---|---|---|
| Windows | 10 eller 11, 64 bitar | 11 |
| Minne | 4 GB | 8 GB eller mer |
| Grafikkort | inget särskilt | NVIDIA med minst 4 GB minne, GTX 900 eller nyare, drivrutin 527 eller senare |
| Ledigt på disken | några MB | 4 GB medan verktygen hämtas, sedan 0,6–1,4 GB |

Att synka mot en undertext går fort på alla sådana datorer. Grafikkortet spelar bara roll när Whisper lyssnar på filmen. Utan ett NVIDIA-kort används processorn, och det tar längre tid. Under **Inställningar** står vad just din dator använder.

**Mer hjälp:** klicka **Hjälp** i programmet.
**Problem?** Klicka **Hjälp**, öppna loggmappen och skicka `log.txt` till den som gav dig programmet.

---

## För utvecklare

### Vad programmet gör
Referensen kan vara ett textspår i en MKV-fil, en separat undertext eller filmens ljud. Undertexter läses in som SRT, ASS, SSA eller WebVTT, och det som sparas är SRT, eller ASS om man väljer ett eget utseende för texten. Ljudet analyseras med taldetektering, Whisper eller båda kombinerat. Ett textspår, eller en separat SRT på filmens originalspråk, kan också **kontrolleras ord för ord med Whisper** innan den svenska texten synkas mot det. Whisper körs på NVIDIA-grafikkort om det finns, annars på processorn.

Programmet jämför *när* det pratas och *när* repliker börjar, inte vad som sägs. Därför fungerar olika språk. Som ett val i Inställningar kan det också jämföra vad raderna betyder, med en flerspråkig språkmodell (se [docs/decisions.md](docs/decisions.md), 2.4.6). Det hanterar förskjutning, fel bildfrekvens (25 ↔ 23,976 fps m.fl.), drift och klipp/reklampauser.

### Bygga
```
powershell -ExecutionPolicy Bypass -File build.ps1
```
Det skapar `Build\TextSync-<version>.exe`, till exempel `Build\TextSync-2.4.exe`. Versionen läses ur `Program.Version` i [src/Program.cs](src/Program.cs), och bygget avbryts om `AssemblyVersion` och `AssemblyFileVersion` inte stämmer med den. Äldre versioner ligger kvar i `Build\`. Kräver bara Windows, med .NET Framework 4.8 som redan finns i Windows 10/11.

- **Lägg in i MKV…** kräver [MKVToolNix](https://mkvtoolnix.download/). Det behövs bara för den knappen.
- Inställningen **Jämför också vad raderna betyder** behöver llama.cpp och språkmodellen bge-m3, cirka 0,5 GB. Programmet frågar och laddar ner dem första gången, till samma mapp som verktygen nedan.
- Ljudsynk och Whisper behöver ffmpeg, whisper.cpp och en språkmodell. Programmet frågar och laddar ner dem första gången, och kontrollerar varje fil mot en SHA-256-summa. De hamnar i `%LOCALAPPDATA%\TextSync\tools`, cirka 1,4 GB med NVIDIA-grafikkort och 0,6–0,7 GB med processorn (det som hämtas följer valet i listan Grafikkort och datorns processor). Loggen och cachen ligger också i `%LOCALAPPDATA%\TextSync`, liksom mappen `undo` med det som behövs för att återställa en säsongssynk.

### Testa
```
powershell -ExecutionPolicy Bypass -File build.ps1 -Test
```
Kommandot bygger testprogrammen i `Build\test\` och kör de syntetiska testerna. Testerna avgör själva om de gick igenom. Sista raden ska vara `RESULTAT: alla … kontroller gick igenom.` Misslyckas en kontroll skrivs en rad som börjar med `FEL:`, och kommandot avslutas med ett fel. Mer om detta, och om felsökningsprogrammen för riktiga filmer, finns i [docs/operations.md](docs/operations.md).

### Dela ut
Kopiera den senaste `TextSync-<version>.exe` från `Build\` till ett USB-minne. Versionen i filnamnet visar vilken version som ligger på minnet. Ingen hjälpfil följer med, så berätta om Windows-varningen (se snabbstarten ovan) när du lämnar över programmet. Varningen visas innan programmet har startat, och då går det inte att nå hjälpen i programmet.

Varje push till GitHub bygger också programmet och släpper `TextSync-<version>.exe` som en release med taggen `v<version>` på https://github.com/ValpenMrT/Text-Sync/releases. En fil som laddas ner därifrån ger oftare Windows-varningen än en fil från USB. Mer om detta finns i [docs/operations.md](docs/operations.md).

Programmet är inte signerat (se [docs/decisions.md](docs/decisions.md)). Versionen står i filnamnet och i fönstrets rubrik, och sätts bara i `Program.Version` i [src/Program.cs](src/Program.cs) (plus de två `Assembly…Version`-raderna, som bygget kontrollerar).

### Obesvarade frågor (tas upp vid nästa körning)
1. **Betydelsejämförelsen i Hel säsong:** inställningen "Jämför också vad raderna betyder" gäller nu också Hel säsong, där resultatet sparas utan att någon ser det. Ska den bara gälla huvudfönstret tills den är provad på riktiga filmer?
2. **Längsta flytt:** betydelsejämförelsen flyttar en rad högst 10 s. Räcker det, eller ska gränsen vara 6 s som i synkmotorns finjustering?

### Dokumentation

| Fil | Innehåll |
|---|---|
| [docs/faq.md](docs/faq.md) | Fullständig hjälp till användare |
| [docs/decisions.md](docs/decisions.md) | Beslutslogg |
| [docs/structure.md](docs/structure.md) | Var koden ligger och varför |
| [docs/operations.md](docs/operations.md) | Bygga, testa, dela ut, loggar, felsökning |
| [docs/next.md](docs/next.md) | Nästa fas och kända begränsningar |
| [CLAUDE.md](CLAUDE.md) | Instruktioner för Claude (språk, dokumentation) |

### Licens
MIT, se [LICENSE](LICENSE).
