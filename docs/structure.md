# Struktur

```
build.ps1          Bygger Build/TextSync-<version>.exe (version ur Program.Version) med csc.exe från .NET Framework (finns i Windows). Skapar ikonen första gången.
                   -Test bygger också testprogrammen i Build/test/ och kör Tests (misslyckas om en kontroll gör det).
.github/workflows/
  release.yml      GitHub Action: vid varje push till main körs build.ps1 -Test, och TextSync-<version>.exe släpps som release med taggen v<version>
README.md          Snabbstart, sedan bygga/testa/dela ut för utvecklare. Delas inte ut på USB.
CLAUDE.md          Instruktioner för Claude: allt på svenska, var dokumentationen finns
CLAUDE.local.md    Sökvägar som bara gäller den här datorn (testfilmen). Inte i git.
src/
  Program.cs       Start, globala felhanterare (visar svenskt felmeddelande och skriver loggen)
  MainForm.cs      Gränssnittet (partial class, delad på flera filer): fält, fönstrets uppbyggnad, tema, dra-och-släpp, knappar, hjälp
  MainForm.Load.cs   Inläsning av referens (film eller SRT), originaltext och undertexten som ska synkas
  MainForm.Edit.cs   Redigera rader med ångra, dela en rad för hand, synka om markerade rader, förslag om radindelning, hoppa till nästa röda rad
  MainForm.Audio.cs  Listorna Ljudspår och Grafikkort, nedladdning av verktyg, spara igenkänd text
  MainForm.Sync.cs   Synken (DoSync), resultatrutan och förhandsvisningen i listan
  MainForm.Caps.cs   Länken "Rätta stora bokstäver" i ruta 2 och i menyn, och Spara texten utan synk
  MainForm.Save.cs   Spara SRT med säkerhetskopia, lägga in i MKV
  MainForm.Play.cs   Spela upp filmen runt en rad (▶ i listan): hittar filmen, klipper ut stället med ffmpeg och väljer texterna
  Player.cs        Filmfönstret (WPF MediaElement i ett vanligt fönster): hoppa, paus, byta text, längd och volym. ffplay är reserv när Windows mediespelare saknas
  SeasonDialog.cs  Fönstret Hel säsong: listan med avsnitt, kön (Synka alla, Avbryt), Byt undertext, Originaltext, Återställ
  SeasonSync.cs    Synkar ett avsnitt i kön utan gränssnitt: väljer referens (textspår, separat originaltext eller ljud), synkar, bedömer och sparar via SeasonUndo
  Season.cs        Parar ihop filmer och undertexter efter avsnittsnummer (SeasonPlan) och återställer en säsongssynk (SeasonUndo, %LOCALAPPDATA%\TextSync\undo)
  Timeline.cs      Tidslinjen under listan (TimelinePanel)
  SettingsDialog.cs Dialogen Inställningar: utseende, bildfrekvensfel, betydelsejämförelse, godkänn förslag automatiskt, text för hörselskadade, formatering.
                   Blir aldrig större än skärmen: inställningarna rullar och OK syns alltid (FitTo)
  SubStyle.cs      Textens utseende (typsnitt, storlek, stil, färg, plats): inställningen, skrivning av ASS, och StyleInfo som läser vilket utseende en fil har.
                   SubStyle.FileBytes väljer SRT eller ASS efter filändelsen
  StyleDialog.cs   Dialogen Textens utseende med förhandsvisning (länken i ruta 2). Bilden ritas av SubtitleView i Player.cs, samma som i filmfönstret
  CueDialog.cs     Dialog för att ändra eller lägga till en rad (start, slut, text)
  SplitDialog.cs   Dialog för att dela en rad i två för hand: markören i texten visar var (Dela rad…, Ctrl+D). Reglerna ligger i Align.cs (SnapSplit, SplitAt, SplitTime)
  Align.cs         Förslag om att slå ihop (2↔1) eller dela (1↔2) rader efter referensens radindelning (dynamisk programmering på tider).
                   Också det som gör som förslagen säger (Apply), AcceptAll för inställningen "Godkänn förslag om radindelning automatiskt",
                   och Resync/LocalShift för "Synka om markerade rader" (ett stycke rader flyttas så att det passar referensen, sedan radindelning)
  Overlap.cs       Rader som syns samtidigt: hittar dem, föreslår rättning (sluta tidigare, börja senare, slå ihop) och rättar. FixNew för Hel säsong
  Theme.cs         Ljust/mörkt läge: paletter, färgbyte på kontrollerna, mörka Windows-delar (rullister, rubriker, titelrad)
  Audio.cs         Ljudreferens: ffmpeg → 16 kHz mono WAV (mittkanal), taldetektering (A), Whisper (B), kombination (A+B), cache.
                   Också orden till text ur ljudet: Whisper (GetTextWords) eller Parakeet via sherpa-onnx (GetParakeetWords: ljudet i bitar om högst 20 s)
  Tools.cs         Hittar/laddar ner ffmpeg, whisper.cpp, språkmodell, Silero, llama.cpp, bge-m3, sherpa-onnx och Parakeet (fasta URL:er + SHA-256), grafikkort, inställningar
  TarBz2.cs        Packar upp .tar.bz2 med egen kod (bzip2-läsare och tar-uppackare), eftersom tar.exe i äldre Windows inte kan bzip2. Används för sherpa-onnx och Parakeet
  TextCheck.cs     Kontroll av textspår mot Whisper ord för ord (varje rad väger ihop hörda ord, talet i ljudet och grannraderna; Solve söker raderna som hör till samma förskjutning, sedan prövning mot talet; ställen utan hörda ord spelas upp igen med Audio.GetWordsAgain, och Witness låter tiderna i filmens andra bildspår hjälpa till); separat SRT på originalspråket synkas först grovt mot ljudet
  Meaning.cs       Jämför vad raderna betyder (inställning): vektorer från llama-server och modellen bge-m3, parning efter betydelse (rader och repliker),
                   rättning av rader som ligger fel, förslag om att flytta repliker mellan rader (Flytta?), växling mot den vanliga synken. Också cachen för vektorerna och en liten JSON-läsare
  Subtitler.cs     Text ur ljudet: gör undertextrader av Whispers eller Parakeets ord (meningsslut, pauser, replikstreck, 2 × 42 tecken), rättar ordtider mot taldetekteringen.
                   Används av länken "Skapa text ur ljudet…" och av valet Ljud C i listan Referens
  Engine.cs        SRT läs/skriv, inläsning av ASS, SSA och WebVTT (Srt.Parse känner igen formatet på innehållet) och synkmotorn
  Sdh.cs           Tar bort text för hörselskadade: [MUSIK], (skrattar), ♪ och talarnamn i versaler
  Markup.cs        Kodade tecken (&amp; → &) och taggar (<i>, <b>, <u>, <s>, <font>): avkodas och lagas alltid vid inläsningen, tas bort som ett val.
                   Också koder från webbsidor (<br>, <p>, <span>), ASS (\N, {\i1}) och MicroDVD ({y:i})
  Quality.cs       Besked om hur säker synken är (Bra / Kontrollera / Osäkert, svaga ställen) och avsnittsnummer i filnamn (varning för fel avsnitt)
  ConfirmDialog.cs Varningsruta med egna knapptexter ("Synka ändå" / "Avbryt")
  Mkv.cs           Minimal Matroska-läsare: spårlista och textundertexter (SRT/ASS/WebVTT, även zlib-komprimerade), och paketen i bildspår (PGS och VobSub)
  Pgs.cs           Läser bildbaserade undertexter (PGS) ur .sup-filer och MKV-paket: tider och bilder
  Ocr.cs           Text ur bilderna med Windows egen textigenkänning (Windows.Media.Ocr), rättning av vanliga läsfel, cache (cache\pgs_*.srt). OtherTimes ger tiderna i filmens andra bildspår till Whisper-kontrollen.
                   Saknas igenkänning blir raderna "(bildtext)" och bara tiderna används
  VobSub.cs        Läser bildbaserade undertexter från dvd ur .idx + .sub och MKV-paket. Ger samma sorts bilder som Pgs.cs
  Casing.cs        Texter med bara stora bokstäver → vanlig skrift, med namn ur referensen och en kort lista
  Claude.cs        Frivillig hjälp av Claude genom användarens egen Claude Code (claude -p): stora bokstäver och läsfel i bildtext. Hanterar aldrig inloggningen
  UpdateCheck.cs   Hämtar vid start listan över releaser på GitHub: finns en nyare version visas bannern under rutorna för filerna i huvudfönstret,
                   med första raden av det som är nytt. Gör också texten till fönstret Nyheter (CleanNotes, NewsText). Hämtningen av en ny version ligger i Installer.cs
  Installer.cs     Installation i C:\Program Files, uppdatering på plats (hämta, kontrollera, byt fil, starta om, ångra vid fel) och avinstallation
  InstallHelper.cs Den del av installationen som kräver administratör: byter eller tar bort programfilen i en skyddad mapp
  InstallDialog.cs Fönstren Installera (välj mapp) och Avinstallera
  NewsDialog.cs    Fönstret Nyheter: vad som är ändrat i varje version, den nyaste först (länken Nyheter bredvid Hjälp, och Vad är nytt? i bannern)
  Log.cs           Loggfil i %LOCALAPPDATA%\TextSync\log.txt
  TextSync.ico     Programikon
test/
  Tests.cs         Tester: synk i 7 scenarier × 3 metoder (G = korta klipp), tid före synk, SRT/teckenkodningar, ASS/SSA/WebVTT, dra-och-släpp-fördelning,
                   spara med säkerhetskopia, MKV-läsning (egen MKV-skrivare, avkortade filer), mkvmerge-inbäddning,
                   matchning av rader (dela, slå ihop, radlängd, mitt i mening, gles referens), dela en rad för hand, synka om markerade rader,
                   text för hörselskadade, kodade tecken och taggar, text ur ljudet (ord → undertexter),
                   hel säsong: parning av filmer och undertexter, återställning, kön från början till slut
  Diag.cs          Felsökning mot riktiga filer: skriver ut avsnitt, träffsäkerhet och rader utan referens
  AudioDiag.cs     Jämför ljudsynk A, B och A+B mot facit (synk mot filmens undertextspår)
  ToolsDl.cs       Hämtar ljudverktygen med programmets egen nedladdningskod
  TextCheckDiag.cs Testar Whisper-kontrollen: orört spår och med flit förskjutet spår
  VadTune.cs       Justerar taldetekteringens gräns mot facit
  QualityDiag.cs   Mäter beskedet mot en riktig film: rätt text, texten baklänges (som ett annat avsnitt) och ett missat klipp
  MeaningDiag.cs   Mäter betydelsejämförelsen mot en riktig film: vad den flyttar, tiden, och om text som förstörts med flit läggs tillbaka
  PairDiag.cs      Visar hur betydelsejämförelsen parar raderna i en riktig film: förslag om flytt, flyttade rader, avvikelser, och raderna runt ett sökord
  SubDiag.cs       Mäter text ur ljudet mot en riktig film: radstarter mot filmens textspår (facit), radlängder, och synk av en svensk text mot den nya texten, A och A+B
  OrigSrtDiag.cs   Separat engelsk SRT (förstörd med flit) → ljud → svensk synk, mot facit
  OrigRunDiag.cs   Kör kedjan separat SRT → ljud (Whisper) → undertext mot riktiga filer, för en film utan textspår: avsnitt, rättningar,
                   Whispers ord och raderna i ett tidsfönster
  OverlapDiag.cs   Visar rader som syns samtidigt efter varje steg i synken, för riktiga filer (med eller utan filmens ljud)
  PgsDiag.cs       Läser ett bildspår i en riktig film, .sup- eller .idx-fil, skriver tid och olästa bilder, och kan spara texten
  CaseDiag.cs      Gör om en vanlig text till versaler, rättar den och räknar rätta ord. Med "claude" sist prövas också Claude (räknas på prenumerationen)
  bin/             Byggda testprogram (skapas av build.ps1 -Test, inte i git)
docs/              Beslut, drift, FAQ, nästa fas (next.md)
```

## Användarhjälp finns på tre ställen

| Var | Omfång |
|---|---|
| `docs/faq.md` | Fullständig hjälp. Här beskrivs allt först. |
| `README.md`, avsnittet "Snabbstart" | Kort snabbstart: Windows-varningen, de tre stegen, ljudsynk i en mening och "klicka Hjälp". Den följer inte med på USB, utan är det ägaren berättar vid överlämningen. |
| `ShowHelp()` i `MainForm.cs` | Kort hjälp i programmet och länk till loggmappen. |

När en funktion ändras eller läggs till som användaren märker: uppdatera faq.md, och kontrollera att snabbstarten i README.md och `ShowHelp()` inte säger emot den. Lägg inte till detaljer i snabbstarten, så hålls den aktuell.

## Synkmotorn (Engine.cs) i korthet

1. **Global sökning:** korskorrelation (FFT) av "tal pågår"-signaler för varje bildfrekvenskandidat. Bästa förskjutning och skala väljs. `FindSpeed` letar också efter andra hastigheter (0,95–1,05), t.ex. en tv-sändning som gick 1,9 % fortare. Då görs hela synken en gång till, och den bästa väljs.
2. **Lokala mätpunkter:** var 10:e sekund (±30 s fönster) beräknas hur väl varje förskjutning inom ±20 s passar. Måttet är 50 % överlapp och 50 % träff på repliksstarter. Starterna gör träffen skarp i tät dialog.
3. **Linjär drift** anpassas robust till mätpunkterna.
4. **Styckvis synk (Viterbi):** hittar avsnitt med olika förskjutning, alltså klipp och reklampauser. Vid varje hopp prövas alla repliker ±25 s runt gränsen, och en enda brytpunkt väljs.
5. **Finjustering per replik:** en andra Viterbi över raderna (±6 s) hittar korta klipp (15–60 s) som mätpunkterna missar. Byte kräver flera rader som är överens, och raderna får inte byta ordning. Vid en gräns mellan två avsnitt får en rad höra till avsnittet före utan kostnad, så att gränsen kan flyttas några rader.
6. **Smart**-läget väljer styckvis synk bara när den är klart bättre än linjär.

Med inställningen "Jämför också vad raderna betyder" körs `Meaning.Apply` efter motorn, se kommentaren överst i `Meaning.Refine`.
