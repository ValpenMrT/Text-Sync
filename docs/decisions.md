# Beslutslogg

Nyast först.

## 2027-01-02 – 2.4.48: Textens utseende går att välja
- **Område:** spara, filmfönstret, Hel säsong
- **Önskemål (ägaren):** kunna ändra typsnitt, placering och stil, ha en rekommenderad standard och se vad texten som synkas använder.
- **Beslut:**
  - **Standard är fortfarande SRT, där spelaren bestämmer.** Texterna i mappen Testing är sådana: inget typsnitt, bara 24 kursiva rader. SRT fungerar på flest ställen.
  - **Ett eget utseende sparas som ASS** (`SubStyle.cs`). Typsnitt och plats i en SRT följs av få spelare och kan visas som text på TV. Ersätter "det som sparas är alltid SRT" i 2.4.27, men bara när man väljer det. Dialogen säger att många TV-apparater inte visar ASS.
  - **Rekommenderat utseende:** Arial, vit, svart kant, längst ner i mitten, 5 % från kanten. Arial finns i Windows och Mac.
  - **Länken i ruta 2 visar filens utseende** och öppnar dialogen. För en ASS-fil går det att ta över den vanligaste stilen (Som i filen).
  - **Ett val för allt:** Spara, Lägg in i MKV, filmfönstret och Hel säsong.
  - **`Film.sv.srt` och `Film.sv.ass` räknas som samma namn** när programmet letar ett ledigt. Den nya får då "synkad" i namnet, så att Hel säsong inte tar fel fil.
- **Granskat** av en oberoende granskare: inget blockerande. Rättat: namnen ovan, Lägg in i MKV… av en sparad ASS-fil, egen färg med tangentbordet, texter som sa SRT, och knappen för rekommenderat utseende byter inte format.
- **Ej provat:** riktiga spelare och TV, riktiga klick, högkontrast.
- **Test:** 434 av 434 kontroller (19 nya).
- **Mätt:** förhandsvisningen jämförd med samma ASS-fil ritad av libass (ffmpeg), tre utseenden: samma radbrytning, plats och storlek på någon bildpunkt när.
- **Också rättat:** filmfönstret visade koden `{\an8}` som text. Raden visas nu överst.

## 2027-01-02 – 2.4.47: Varning, förslag och rättning när två rader syns samtidigt
- **Område:** resultatet, redigering, Hel säsong
- **Önskemål (ägaren):** Blacklist S01E19 blev bra synkad, men text överlappade på några ställen. Programmet ska varna, föreslå och kunna rätta det automatiskt.
- **Orsak:** filerna hade inga överlappningar, synken gjorde dem. Finjusteringen per rad får lägga en rad upp till 0,1 s in i grannen, och avsnitten justeras sedan med högst 0,06 s var.
- **Beslut:**
  - **Varningen syns alltid under resultatet**, raderna är märkta ≡, och förslaget står i tipsrutan. Länken **Rätta överlappningar** rättar allt som synken orsakade i ett steg som Ctrl+Z ångrar.
  - **Regler** (`Overlap.cs`): den första raden slutar när nästa börjar. Hinner den inte läsas då (20 tecken per sekund, minst 0,5 s) börjar nästa rad högst 0,3 s senare. Annars slås raderna ihop, med replikstreck, om de börjar inom 0,5 s från varandra och får plats på två rader. Annars rättas inget, och varningen säger att det behöver göras för hand.
  - **Överlappningar som fanns i filen från början lämnas** (t.ex. en skylt under en replik). De visas, och går att rätta med högerklick. Rader på olika plats i bilden (`{\an8}`) räknas inte.
  - **Hel säsong rättar tiderna automatiskt**, eftersom ingen ser resultatet innan det sparas. Rader slås inte ihop där.
  - **Synkmotorn är inte ändrad.** Raderna ligger där de passar bäst, och bara sluttiden behövde rättas.
- **Mätt, S01E19** mot den engelska texten som den är: 4 överlappningar efter synken, 6 med betydelsejämförelsen, som mest 0,15 s. Inga kvar efter rättningen. Med originaltexten synkad mot filmens ljud: 1 respektive 3, som mest 0,1 s.
- **Provat** i det riktiga fönstret inifrån samma process: varning, förslag, rättning och ångra. Ej provat: riktiga klick, högerklicksmenyn och en riktig säsong.
- **Granskat** av en oberoende granskare: inget blockerande. Rättat efter granskningen: skyltar som låg så i filen, överlappningar under en lång rad, rader överst i bilden, och när rader slås ihop.
- **Test:** 415 av 415 kontroller (16 nya).
## 2027-01-02 – 2.4.46: Texter i en annan hastighet, och en rad sist i filen med versionen
- **Område:** synkmotorn, spara
- **Fel (ägaren):** Blacklist S01E17 (4K, utan textspår) gick inte i takt på flera ställen. Den svenska texten synkades med en separat engelsk SRT som hjälp (HDTV-LOL).
- **Orsak:** den engelska texten är gjord för en tv-sändning som gick cirka 1,9 % fortare än filmen. Felet växer jämnt, från någon sekund i början till 45 s i slutet. Motorn prövade bara kända bildfrekvenser och byggde därför en trappa av 34 avsnitt med fast förskjutning. Den svenska texten ärvde felen.
- **Beslut:**
  - **Motorn söker också hastigheter mellan 0,95 och 1,05** (`SyncEngine.FindSpeed`). Hela synken görs då en gång till med den hastigheten, och den väljs bara om passformen blir mer än 0,02 bättre. Annars är resultatet exakt som förut.
  - **Sökningen följer rutan Upptäck bildfrekvensfel**, och hastigheten står under Detaljer.
  - **Raden "Synkad med Text Sync <version>" läggs sist i synkade texter**, en halv sekund efter sista repliken, i 0,1 s. Ägaren ville inte ha det i filnamnet. Den läggs både i SRT och i MKV-kopian, också i Hel säsong, men inte i en text som bara är skapad ur ljudet eller sparad utan synk. Text Sync tar bort raden vid inläsningen, så den syns bara i andra program.
- **Mätt, S01E17** (mot Whispers ord): den engelska texten före ord för ord-kontrollen hade 46 % av de jämförda raderna inom 1 s, nu 96 %, och kontrollen behöver inte rätta något. Den svenska texten fick 6 avsnitt (förut 28), och 89,5 % av radstarterna inom 0,5 s från en engelsk rad (förut 84,0 %).
- **Andra texter:** S01E05, S04E01 och Underworld: Blood Wars behåller den vanliga synken. Sökningen tar 1–3 s, och hittas en annan hastighet görs synken två gånger.
- **Inte klarlagt:** synken som ägaren gjorde kördes på en annan dator, och loggen därifrån är inte läst. Omsynken här gav samma sorts fel men inte exakt samma tider.
- **Ej provat:** att spara i fönstret med riktiga klick, och hur raden ser ut i en TV eller spelare.
- **Test:** 399 av 399 kontroller (15 nya).

## 2027-01-01 – 2.4.45: Programmet installeras i Program Files
- **Område:** installation, säkerhet
- **Önskemål (ägaren):** programmet ska installeras där Windows normalt lägger program, inte i något som ser ut som en temp-mapp. Ersätter standardmappen `%LOCALAPPDATA%\Programs\Text Sync` i 2.4.44 och att mappar som kräver administratör nekades.
- **Beslut:**
  - **Standardmappen är `C:\Program Files\Text Sync`.** En egen mapp går fortfarande att välja.
  - **Windows frågar om lov en gång** vid installation, uppdatering och avinstallation. Det är priset för en skyddad mapp. Behörigheten på mappen luckras inte upp för att slippa frågan: då kunde andra program byta ut filen.
  - **Bara filbytet görs med administratörsrätt** (`InstallHelper.cs`). Samma hjälpprocess väntar tills den nya versionen har startat, och städar eller ångrar sedan. Text Sync självt körs aldrig som administratör.
  - **Kontrollsumman kontrolleras en gång till** av hjälpprocessen, i minnet, innan filen skrivs.
  - **2.4.44 flyttas inte automatiskt.** Den uppdateras där den ligger. Installerar man med en nyare fil föreslås Program Files, och den gamla filen tas bort.
  - **Raden i Windows lista gäller det egna kontot**, men filen är gemensam. En äldre fil nekas därför om mappen redan har en nyare version.
- **Granskat** av en oberoende granskare: inget blockerande. Rättat: den gamla filen tas bort bara när den nya har startat, filer från ett annat konto, och ångring när hjälpprocessen misslyckas. Kvar: är en gammal version öppen när man flyttar från en skyddad mapp till en annan kan dess fil bli kvar.
- **Provat av ägaren** med den färdiga filen: installation i Program Files och avinstallation. Ej provat: uppdatering med ett klick från Program Files, och en dator där administratören är ett annat konto.
- **Test:** 384 av 384 kontroller (7 nya).

## 2027-01-01 – 2.4.44: Programmet går att installera och uppdaterar sig med ett klick
- **Område:** installation, drift, säkerhet
- **Önskemål (ägaren):** programmet ska gå att installera med valfri mapp och en föreslagen standard, och ett klick på uppdatera ska stänga programmet, installera och öppna den nya versionen. Ersätter beslutet i 2.4.26 att programmet inte byter ut sig självt.
- **Beslut:**
  - **Samma exe-fil installerar, uppdaterar och avinstallerar** (`Installer.cs`). Inget separat installationsprogram att bygga, dela ut eller få blockerat. Det går fortfarande att köra utan att installera.
  - **Standardmappen är `%LOCALAPPDATA%\Programs\Text Sync`**, för den inloggade användaren. Mappar som kräver administratör nekas med en förklaring, annars hade varje uppdatering gett en fråga från Windows.
  - **Uppdateringen:** filen hämtas till installationsmappen, kontrolleras, byter plats med den som körs (Windows tillåter namnbyte på en exe-fil som körs) och startas. Den gamla stängs först när den nya har visat sitt fönster. Kan den nya inte startas, eller kraschar den innan dess, läggs den gamla tillbaka. Det gäller också när man installerar över en äldre version.
  - **Utan kontrollsumma görs ingen automatisk uppdatering.** Reservflödet saknar den, så programmet frågar GitHubs API en gång till och ber annars användaren försöka senare.
  - **En äldre fil byter aldrig ut en nyare installation.** Länken Installera… erbjuder då att öppna den installerade versionen.
  - **Osparad text:** programmet frågar innan det startar om.
  - **Avinstallera** finns i Windows lista. Inställningar och verktyg tas bort bara om man kryssar i det.
- **Invändning:** i 2.4.26 valdes webbläsaren för att användaren skulle se Windows-varningen för en osignerad fil. Den varningen visas inte vid en automatisk uppdatering. Skyddet är i stället att filen bara hämtas via https från projektets egna releaser och kontrolleras mot GitHubs SHA-256 och versionsnumret. Det skyddar inte om någon tar över GitHub-kontot, så tvåstegsinloggning där är viktigt.
- **Granskat** av en oberoende granskare: inget blockerande. Rättat: den förra versionen sparas tills den nya har startat, återställningen gör nya försök om filen är låst, krasch vid start, kravet på kontrollsumma, nedgradering via Installera…, kopior av överskrivna undertexter (`undo`) tas aldrig bort vid avinstallation, `%` i mappnamnet och texterna för den som har svarat nej till installation.
- **Provat** med isolerade provbyggen och en lokal server i stället för GitHub: uppdatering 2.4.40 → 2.4.44 (den nya var framme ungefär en sekund efter hämtningen), krasch vid start, fel kontrollsumma, nekad start och avinstallation. I felfallen var den gamla kvar och igång. Ej provat: riktiga musklick i fönstren Installera och Avinstallera, en uppdatering från GitHub på riktigt, en spärr från Smart App Control och högkontrast.
- **Test:** 377 av 377 kontroller (14 nya).

## 2027-01-01 – 2.4.43: Eget filmfönster, och ett klick tillbaka till alla rader
- **Område:** listan, uppspelningen
- **Önskemål (ägaren):** en lättåtkomlig knapp tillbaka till alla rader, kunna visa bara raderna märkta med en triangel, välja hur långt klippet är, hoppa bakåt i det, en volym som sparas och ett lätt sätt att se den engelska texten.
- **Beslut:**
  - **Knappen Visa alla rader** syns bredvid Visa så länge listan visar ett urval.
  - **Triangeln tolkades som ⚠** (svaga ställen), eftersom ▶ finns på varje rad. Ny ruta i resultatet och nytt val i Visa (`ViewWeak`).
  - **Eget filmfönster (`PlayerForm`) i stället för ffplay.** ffplay har inga knappar och kan inte tala om vilken volym man valde. Windows egen mediespelare (WPF MediaElement) följer med .NET Framework, så inget nytt behöver hämtas.
  - **Filmen spelas aldrig direkt.** ffmpeg gör ett klipp i H.264 och AAC i MP4, som Windows kan utan extra codecs. Mätt: bara Microsofts avkodare laddas (`msmpeg2vdec.dll`, `mfmp4srcsnk.dll`), trots att ägaren har egna codecs installerade.
  - **Texten ritas av programmet** och bränns inte in. Därför går bytet mellan svenska, engelska och båda direkt, och ändringar i listan syns i ett öppet fönster.
  - **Fönstret stängs inte när klippet är slut**, annars går det inte att hoppa tillbaka.
  - **ffplay är reserv** i Windows N, där mediespelaren saknas. Där används den sparade längden och volymen, men de kan inte ändras i fönstret. Misslyckas Windows spelare av en annan orsak används reserven för det klippet, och efter två fel tills programmet stängs.
- **Granskat** av en oberoende granskare: inget blockerande. Rättat: filmen pausas när en dialog öppnas (den gick inte att tysta), ett enstaka fel stänger inte av filmfönstret, tangenterna styr filmen också efter byte av rad, mellanslag på en fokuserad knapp, piltangenter på volymen, strecket nära filmens slut, fel språknamn efter en tidigare Whisper-synk och dvd-filmer med avlånga bildpunkter.
- **Provat i fönstret** med Blacklist S01E05 (4K) i mörkt läge vid 200 % skalning: urvalen och knappen, hopp, slut och spela igen, svenska, engelska och båda, ny längd, volymen i ett nytt fönster, att klippet tas bort, och reserven ffplay. Ej provat: riktiga musklick och tangenter, Windows N, högkontrast.
- **Test:** 363 av 363 kontroller (7 nya).

## 2026-12-28 – 2.4.42: Separat text på filmens språk i Hel säsong
- **Område:** Hel säsong
- **Önskemål (ägaren):** stöd för separat engelsk text i Hel säsong också. Ersätter 2.4.41:s tips att gå via huvudfönstret.
- **Beslut:**
  - **Hittas automatiskt:** undertexter med en annan språkkod än den önskade som hör till avsnittet (`SeasonItem.OrigCandidates`). Tvingad text räknas inte. En fil utan språkkod gissas aldrig, men går att välja själv.
  - **Används automatiskt bara när filmen saknar egen text**, Referens står på Automatiskt, Whisper kan användas och texten är på ljudspårets språk (`SeasonSync.OrigFor`). Filmens egen text är säkrare och går fortare.
  - **Knappen Originaltext…** väljer en fil för ett avsnitt, eller ingen. Ett eget val gäller alltid, även om filmen har egen text.
  - **Går den inte att använda** (fel språk, inget ljud) synkas avsnittet som om den inte fanns. Det står på raden och under listan.
  - Samma kedja som i huvudfönstret (`TextCheck.AlignFilm`), så att **Öppna i huvudfönstret** visar samma resultat.
- **Provat i fönstret** med fyra avsnitt på 12 minuter ur 17 Again: engelsk text med fel tider (Bra, 120 av 120 svenska rader inom 0,3 s), ingen engelsk text (ljudet, Kontrollera och tips), text på fel språk (ljudet, och det stod på raden) och film med egen bildtext (den användes). Också egna val med knappens funktion och Öppna i huvudfönstret. Menyn i Originaltext… och filväljaren provades med riktiga musklick efter släppet: alla val fungerade. Ej provat: en dator utan NVIDIA-kort.
- **Granskat** av en oberoende granskare: inget blockerande, åtta fynd som alla är rättade. Viktigast: språkkoder som `en-US` kändes inte igen, undertexten som synkas kunde bli sin egen referens, en text till en annan version av filmen gav sämre resultat än ljudet (nu används ljudet), och Öppna i huvudfönstret kunde ta med fel text.
- **Test:** 356 av 356 kontroller (5 nya).

## 2026-12-27 – 2.4.41: Tips när en separat text på filmens språk hjälper
- **Område:** huvudfönstret (ruta 1 och resultatet), Hel säsong, Hjälp, vanliga frågor
- **Önskemål (ägaren):** ge tips i programmet när en extern engelsk text, även en som inte är i synk, kan hjälpa.
- **Beslut:**
  - **Tipset visas bara när det gör nytta:** när filmen saknar egen text, eller bara har tvingad text (`MainForm.OrigHelps`). Har filmen vanlig text eller bildtext visas inget tips.
  - **Tre ställen:** i ruta 1 när filmen öppnas, i resultatet när beskedet inte är Bra, och på avsnittet i Hel säsong när det inte blev Bra. Hel säsong kan inte ta emot en sådan text, så tipset visar vägen via huvudfönstret.
  - **Det står "på filmens språk (t.ex. engelska)"**, för Whisper jämför texten med det som sägs. En engelsk text till en fransk film hjälper inte.
  - Länken i ruta 1 har fått en förklaring som också säger att Whisper kan behöva hämtas.
- **Rättat på vägen:** när texterna ovanför listan blev en rad högre klämdes tidslinjen ihop till halva höjden. Nu får den tillbaka sin höjd, även den man själv har dragit till.
- **Provat i fönstret** med en film utan text (tips i ruta 1, i resultatet och i Hel säsong) och en film med bildtext (inget tips). Ej provat: att dra i avdelaren och sedan synka.
- **Test:** 351 av 351 kontroller (2 nya).

## 2026-12-27 – 2.4.40: Whisper lyssnar en gång till där inget hördes, och bildtextens tider hjälper till
- **Område:** synk (huvudfönstret, separat SRT på originalspråket och Hel säsong), Inställningar
- **Önskemål (ägaren):** prova en större Whisper-modell där inget hördes, använda tiderna ur PGS-texten när Whisper inget hör, anpassa modellen efter hårdvaran och visa rekommenderade systemkrav.
- **Beslut:**
  - **Den större modellen används inte.** `large-v3` (q5) provades på ställena där inget hördes: 66 % av de missade raderna hördes då i Blacklist och 54 % i Underworld, mot 66 % och 59 % med dagens turbo på samma sätt. Den tar ungefär 2 GB grafikminne mot 1 GB och är långsammare.
  - **Det som hjälper är att lyssna en gång till** med samma modell, bara på de ställena (med 8 s på var sida), utan taldetektering och utan minne av det som skrivits (`-mc 0`). Att spela hela filmen en gång till gav sämre resultat än utvalda ställen. Parakeet utöver det gav nästan ingenting.
  - **Tiderna i filmens andra bildspår (PGS, VobSub) vittnar i ett andra steg** (`TextCheck.Witness`). Först rättar orden och talet ensamma. I ett enda steg skulle ett bildspår med samma fel som texten hindra rättningen (38 % rättade i stället för 87 %). Hur mycket bildtexten är värd mäts i varje film, och den räknas inte där de hörda raderna säger emot den.
  - **I en scen där inget ord hördes** måste talet i ljudet också stödja flytten (`ImageSpeech`), för där kan det lika gärna vara bildtexten som är fel.
  - **Spåret som kontrolleras vittnar aldrig om sig självt.** Högst två andra bildspår läses, och de läses samtidigt som bildtexten när det går.
  - **Modell efter datorn** (`Tools.ModelFor`): turbo på NVIDIA-kort med minst 2 GB, och på processorer med minst 16 trådar och 16 GB minne, annars small. En modell som redan är hämtad används. Är mindre än 1 100 MB grafikminne ledigt körs Whisper på processorn den gången.
  - **Systemkraven** står i Inställningar (med vad den egna datorn använder), README och vanliga frågor.
- **Mätt från början till slut** på fyra filmer med ungefär 40 fel per film (5–60 s långa, 1,5–8 s stora). Ställena att lyssna på valdes ur den felaktiga texten, som i programmet. Omgång 2 kördes när metoden var färdig:

  | Film (omgång 2) | 2.4.39 | + ny lyssning | + tiderna i PGS |
  |---|---|---|---|
  | Blacklist S04E01 | 142 av 155 | 141 | ingen PGS |
  | Underworld: Blood Wars | 143 av 218 | 174 | ingen PGS |
  | 17 Again | 271 av 326 | 279 | 302 |
  | 13 Hours | 422 av 477 | 453 | 462 |
  | **Alla** | **83 %** | **89 %** | **92 %** |
  | Skadade rätta rader | 3 | 2 | 2 |

  I omgång 1, som marginalen på 8 s valdes på, gick tre av filmerna från 68 % till 79 % med ny lyssning. Med `small` i båda lyssningarna blev det 81 % i Blacklist mot 95 % med turbo, och 57 % mot 58 % i Underworld.
- **Fel i bildtexten:** med rätt text och bildtext som är fel just där inget hördes flyttades inga rätta rader i 124 försök (22 utan kravet på talet). Felfria texter ändras inte på någon rad.
- **Hastighet** (180 s ljud, RTX A2000 och i7-12800H): turbo på grafikkortet 33 gånger filmens fart, small på processorn 9–17 gånger, turbo på processorn 4 gånger med 4 trådar och 9 gånger med 16.
- **Granskat** av en oberoende granskare: inga blockerande fel. Rättat efter granskningen: fel i bildtexten i ohörda scener, fel modell när grafikkortet är upptaget, lång väntan före felbeskedet vid fel språk, Avbryt i sista steget, halva filer i cachen och varningen för långsam processor.
- **Provat i fönstret** (Hel säsong, två stycken på 35 minuter med inlagda fel): 32 av 32 fel rättades i S04E01 och 20 av 25 i 17 Again, 6 av dem med hjälp av bildtexten. Separat SRT på originalspråket provades i fönstret efter släppet (17 Again, 35 minuter, engelsk SRT 3 s fel plus 25 rader med extra fel): 18 av 25 rättades, 4 av dem med hjälp av bildtexten, inga rätta rader skadades och alla 438 svenska rader hamnade inom 0,3 s. Ej provat: Whisper på processorn i fönstret.
- **Begränsningar:** ingen av ägarens filmer har både ett textspår och bildtext, så det är provat med text som lästs ur bilderna. Säger bildtexten och texten emot varandra i en scen där varken ord eller tal ger besked ändras inget.
- **Test:** 349 av 349 kontroller (7 nya).

## 2026-12-27 – 2.4.39: Whisper-kontrollen rättar också fel under 30 sekunder
- **Område:** synk (huvudfönstret, separat SRT på originalspråket och Hel säsong)
- **Önskemål (ägaren):** även fel under 30 sekunder ska rättas, så noga det går. Målet är 100 %.
- **Beslut:**
  - **Varje rad väger ihop allt som talar för eller emot en flytt** (`TextCheck.Solve`): var Whisper hörde radens ord, också för rader med ett enda ord, hur raden passar talet i ljudet, och hur den hamnar bland grannarna. Rader som talar för samma förskjutning bildar en rättning. Nivåerna från 2.4.38 används bara för att avgöra om texten går att kontrollera.
  - **Ord nära ett utdraget ord väger mindre.** Där ligger Whispers tider oftare fel (3–15 % mot 0–3 %).
  - **En rättning kräver minst två rader och minst en hörd rad.** Rader utan belägg i änden flyttas inte på en gissning.
  - **Talet läses alltid**, inte bara när orden räcker till en rättning. Annars rättas 4–9 procentenheter färre rader i korta fel. Går det inte att läsa används en text som orden inte vill ändra ändå, men ingen rättning görs utan talet.
  - **Scener utan hörda ord mitt i ett långt fel** följer med när rättningarna på båda sidor är lika stora och minst fyra gånger så långa som luckan. Annars blev 60 rader kvar i Underworld.
  - **Två fel intill varandra åt olika håll:** en rättning får inte dra med sig rader som har belägg för den andra.
- **Mätt på fem filmer** (Blacklist S01E05 och S04E01, 17 Again, Underworld: Blood Wars, 13 Hours) med fel på 1,5–8 s på slumpade ställen, två slumpfrön, 5 219 fel. S01E05 och 13 Hours användes inte när metoden togs fram, men resultatet på dem är med i valet av de två sista reglerna. Andel rättade rader, och rätta rader som skadades:

  | Felets längd | 2.4.38 | 2.4.39 | Skadade 2.4.38 | Skadade 2.4.39 |
  |---|---|---|---|---|
  | 5 s | 9 % | 63 % | 20 | 8 |
  | 10 s | 36 % | 73 % | 172 | 19 |
  | 15 s | 51 % | 78 % | 229 | 25 |
  | 20 s | 59 % | 81 % | 294 | 15 |
  | 30 s | 68 % | 85 % | 325 | 40 |
  | 60 s | 81 % | 90 % | 559 | 37 |
  | 5 min | 93 % | 96 % | 638 | 36 |

- **Texter utan fel:** ingen rad ändras i någon av de fem. I 13 försämrade varianter av dem (rader eller ord borttagna, tider rubbade) ändrades 11 rader en gång i 13 Hours med ±0,6 s rubbade tider, 12 rader en gång i S01E05 när talet inte användes, och 6 rader en gång i 17 Again när 70 % av raderna var borta. Den sista kom i en större mätning innan de två sista reglerna.
- **Varför inte 100 %:** 908 missade rader i korta fel gicks igenom. 70 % saknar ord som Whisper hört, 10 % har bara ord intill ett utdraget ord, 10 % är tvetydiga eller ensamma, och resten är svaga belägg eller fel förskjutning. Att gissa skulle skada rätta rader.
- **Provat och förkastat:** rättningar som bara bygger på att rader krockar (lika många skadade som rättade), en andra genomgång av den rättade texten (ingen skillnad), och hårdare delning mellan två fel intill varandra (upp till 116 färre rättade rader när hela filmen är förskjuten).
- **Granskat** av en oberoende granskare. Den hittade att fel intill varandra blockerade varandra och att en film där talet inte gick att läsa stoppade kontrollen. Båda är rättade.
- **Provat i fönstret** (Hel säsong, fyra exemplar av S04E01): 20 s fel med 2 s (8 rader) rättades helt, och de 6 svenska rader som blev fel utan kontrollen blev rätt. 5 s fel (2 rader, inget ord hört) och 10 s fel (4 rader, två hörda) hittades inte, men de svenska raderna blev rätt ändå. Avsnittet med rätt text ändrades inte. Fyra avsnitt tog knappt fem minuter med NVIDIA RTX A2000.
- **Begränsningar:** ligger delar mer än en minut fel, eller är bildfrekvensen fel, kan redan felaktiga rader flyttas till ett annat felaktigt ställe. Skillnader under 1 s rättas inte.
- **Test:** 342 av 342 kontroller (6 nya).

## 2026-12-27 – 2.4.38: Whisper-kontrollen rättar kortare fel
- **Område:** synk (huvudfönstret, separat SRT på originalspråket och Hel säsong)
- **Önskemål (ägaren):** kontrollen ska även rätta kortare fel.
- **Beslut:**
  - **Fler säkra jämförelser:** alla ord på raden röstar på var den hörs, inte bara de tre första. 54–81 % av raderna går att jämföra (förut 19–64 %), och tiden är medianen över orden.
  - **Nivåer i stället för median över 9 rader:** den mest sannolika förskjutningen söks genom hela filmen, och varje byte av nivå kostar. Det räcker oftast med tre eller fyra rader som är överens. En ensam avvikande rad ger ingen rättning.
  - **Nivån noll är "i takt med talet"**, inte spårets vanligaste avvikelse. Därför går det också att rätta när mer än hälften av spåret är fel. Regeln om 60 % från 2.4.37 gäller nu hur väl nivåerna förklarar spåret.
  - **Varje rättning prövas mot taldetekteringen**, nu också för filmens egen text (TextCheck.CheckFilm, samma i båda fönstren). Talet läses bara när det finns något att rätta. En rättning tas tillbaka om raderna passar talet mer än 0,05 sämre per rad. I 2.4.37 krävdes att de passade bättre, och det tog bort för många riktiga rättningar.
  - **Rader utan stöd vid gränsen** ("Hey!") läggs på den sida där de passar talet bäst, och står annars kvar.
- **Mätt på fem filmer** (Blacklist S01E05 och S04E01, 17 Again, Underworld: Blood Wars, 13 Hours) med fel på 1,5–8 s på slumpade ställen. Lägsta och högsta andel rättade rader:

  | Felets längd | 2.4.37 | 2.4.38 |
  |---|---|---|
  | 30 s | 0–19 % | 45–77 % |
  | 60 s | 9–43 % | 67–89 % |
  | 2 min | 29–53 % | 72–97 % |
  | 5 min | 30–75 % | 86–98 % |
  | 15 min | 0–70 % | 92–99 % |

- **Fel i 2.4.37 som upptäcktes:** utan taldetekteringen flyttades rätta rader i orörda spår: 58 i 17 Again, 13 i Underworld och 9 i S01E05, 1,0–1,9 s. Whisper smetar ut ord över pauser. Nu ändras ingen rad i de fem orörda spåren.
- **Gränsen −0,05:** utsmetade ord gav −0,31 och −0,40 per rad.
- **Provat och förkastat:** undantag från talprövningen för stora förskjutningar (behövdes inte), och hårdare krav för att flytta rader vid gränsen (färre rättade).
- **Provat i fönstret** (Hel säsong, fyra exemplar av S04E01): 40 s fel med 3 s och 60 s fel med 2 s rättades helt, och de svenska raderna hamnade inom 0,15 s från rätt läge. Med 60 s-felet var 8 svenska rader fel utan kontrollen, 0 med den. Ett fel på 20 s som bara rörde två rader hittades inte.
- **Begränsning:** under ungefär en halv minut är det slumpen som avgör, eftersom det finns för få rader att jämföra.
- **Test:** 336 av 336 kontroller (2 nya).

## 2026-12-27 – 2.4.37: Whisper-kontroll i Hel säsong
- **Område:** synk / GUI
- **Önskemål (ägaren):** Whisper-kontroll också i Hel säsong.
- **Beslut:**
  - Ett nytt val i listan Referens: **Automatiskt – med Whisper-kontroll av filmens text**. Samma kontroll som i huvudfönstret, för textspår och bildtext. Avsnitt utan text synkas med ljud A+B, eftersom Whisper ändå används.
  - Går kontrollen inte att göra för ett avsnitt synkas det ändå, och det står på raden ("utan Whisper-kontroll").
  - **Öppna i huvudfönstret** väljer samma sätt att använda filmens text som kön.
  - **Ny regel i kontrollen, också i huvudfönstret:** är mindre än 60 % av de jämförda raderna överens om en nivå rättas inget, och avsnittet får beskedet Kontrollera. Förut kunde rätta rader förstöras när ungefär hälften av textspåret var fel. I en kö granskar ingen resultatet, så det är säkrare att låta bli.
- **Mätt (Blacklist S04E01 och ett klipp på åtta minuter, med fel lagda med flit):** överens 31–38 % när rätta rader förstördes (26, 3 och 56 rader), 68–83 % när rättningarna blev rätt eller inget behövdes. Priset: i ett fall med 15 minuter fel (51 % överens, 233 rader rättade och 9 förstörda förut) rättas inget längre.
- **Förkastat:** att pröva varje rättning mot taldetekteringen, som för separata SRT-filer. Det hindrade skadan men tog bort de flesta riktiga rättningarna (59 rader blev 11).
- **Begränsning:** ett fel på under ungefär två minuter upptäcks oftast inte (15–27 rader förskjutna 2 s rättades inte).
- **Provat i fönstret:** Blacklist S04E01 med fem minuter engelsk text förskjutna 3 s: 41 svenska rader blev fel utan kontrollen och 8 med den. Avsnittet med rätt text ändrades inte alls. Klippet där hälften var fel fick Kontrollera. Fyra avsnitt tog två minuter med NVIDIA RTX A2000.
- **Test:** 334 av 334 kontroller (2 nya).

## 2026-12-27 – 2.4.36: Dvd-texter (VobSub), val för bildtext, och stora bokstäver i Hel säsong
- **Område:** synk / GUI
- **Önskemål (ägaren):** rätta stora bokstäver också i Hel säsong, kunna välja att bildtexten bara ger tider eller både tider och text eller tal, och kunna läsa texter från dvd.
- **Beslut:**
  - **VobSub** läses ur MKV och filparet `.idx` + `.sub` med egen kod (`VobSub.cs`). Bilderna går genom samma textigenkänning, sparade resultat och val som PGS. Färgtabellen i dvd-filer kan vara fel, så konturen känns igen på att den gränsar mot det genomskinliga.
  - **Referens** har tre val per bildspår: tider och text (förvalt), bara tiderna, och kontroll mot talet med Whisper (samma val som för vanliga textspår). I Hel säsong finns valet bara tiderna. Kontroll mot talet finns inte i Hel säsong, varken för bildtext eller vanlig text.
  - **Rätta stora bokstäver** är en kryssruta i Hel säsong, av från början. Är den av står det i beskedet att texten har stora bokstäver. Claude används om det är påslaget i Inställningar, och slås av för resten av kön om det slutar fungera.
  - Små bilder förstoras mjukt i stället för med trappsteg. Kursiva l som läses som snedstreck rättas.
- **Provat:** dvd-texter skapade med ett fristående skript och lästa av MKVToolNix, eftersom ingen riktig dvd-text fanns på datorn. Tiderna stämde exakt. Av orden lästes 97–99 % rätt i vanlig stil och 95 % i kursiv. Synken mot svensk text gav rätt förskjutning inom 0,01 s, och Hel säsong med två dvd-filmer gav Bra på båda. Whisper-kontroll med PGS provades på åtta minuter av en riktig film: alla rader i takt.
- **Inte provat:** texter från en riktig dvd, och Windows 10.
- **Kvar:** VOB-filer direkt från skivan går inte att läsa. Ett filpar `.idx` + `.sub` bredvid filmen används inte i Hel säsong, bara spår inne i filmen.
- **Test:** 332 av 332 kontroller (9 nya).
- **Product-check (oberoende granskning):** inget blockerande. Rättat före släppet: en bildtextfil som dras in med filmen nämns i ett meddelande, anvisningen om stora bokstäver i Hel säsong stämmer med knapparna, beskedet i ruta 1 följer det valda språket, sparad bildtext från 2.4.35 läses om, och FAQ:n använder rätt namn på valen.

## 2026-12-27 – 2.4.35: Bildtext (PGS) som referens, rättning av stora bokstäver, och frivillig hjälp av Claude
- **Område:** synk / GUI / data
- **Önskemål (ägaren):** läsa PGS-texter för att synka mot svensk text, kunna ta hjälp av Claude med en egen prenumeration om det behövs, och göra om texter med bara stora bokstäver. Prenumerationen ska vara frivillig och bara ge vissa extra funktioner. Saknas textigenkänning i Windows ska användaren få veta vad som krävs.
- **Beslut:**
  - **PGS** läses ur MKV och `.sup` med egen kod (`Pgs.cs`). Texten läses med Windows egen textigenkänning (`Windows.Media.Ocr`, Windows 10 och 11): inget att ladda ner och inget lämnar datorn. Saknas den förklaras vad som behövs, och synken görs med bara tiderna. Ordningen för referensen är textspår, bildtext, ljud, också i Hel säsong.
  - **Stora bokstäver** rättas med egna regler (`Casing.cs`). Namnen hämtas ur referensen, så rättningen blir bäst efter synken. Den går att ångra.
  - **Claude** används genom användarens egen, oförändrade Claude Code (`claude -p`), för att Anthropics villkor inte tillåter att andra program erbjuder inloggning med claude.ai. Text Sync hanterar inga inloggningsuppgifter. Två val, båda av från början. Inga verktyg är tillåtna i frågorna, och svar som ändrar annat än de ska används inte.
  - **Synken görs inte av Claude.** Betydelsejämförelsen på datorn gör redan det arbetet.
- **Provat:** två Blu-ray-filmer med engelska och svenska PGS-spår. Av 3 492 engelska bilder gick 4 inte att läsa. Den svenska texten flyttades med flit (förskjutning, annan bildfrekvens och ett klipp) och synkades tillbaka: i den ena filmen låg alla rader inom 0,3 s, i den andra 92–98 %, där spåren på skivan själva skiljer sig med upp till 0,3 s. Resultatet blev detsamma med bara tiderna. Stora bokstäver: 97–98 % av orden rätt med egna regler och 98 % med Claude (mätt på 260 rader, där de egna reglerna fick 97 %; en del av avvikelserna är facits eget skrivsätt, till exempel Ok i stället för OK).
- **Inte provat:** en dator utan textigenkänning, installationen av Claude Code från knappen, och Windows 10.
- **Kvar:** VobSub (dvd) går inte att läsa. Hel säsong rättar inte stora bokstäver.
- **Product-check (oberoende granskning):** inget blockerande. Åtta brister rättades före släppet: en bild som inte går att läsa stoppar inte längre hela läsningen, ett svar från Claude i fel form sparas inte som lyckat, rättningen före synken går att ångra, Spara texten utan synk följer Inställningar, förslagen Flytta? finns kvar efter rättningen, filer med `.bildtext.` tas inte som undertext i Hel säsong, Avbryt fungerar också medan Claude Code kontrolleras, och texten läses om när ett nytt språk har installerats i Windows. Ingen kontroll på Windows 7, 8.1 eller 10.
- **Test:** 323 av 323 kontroller (13 nya).

## 2026-11-19 – 2.4.34: Parakeet packas upp med egen kod, inte med tar.exe
- **Område:** drift / verktyg / GUI
- **Vad som hände (en vän, via ägaren):** synk med Parakeet stannade med "Verktyget kunde inte packas upp. Det kan vara för lite ledigt utrymme på disken." tre gånger i rad i 2.4.26. I loggen stod `tar.exe: Error opening archive: Can't initialize filter; unable to run program "bzip2 -d"`.
- **Orsak:** sherpa-onnx och Parakeet-modellen finns bara som `.tar.bz2`, och de packades upp med `tar.exe` ur Windows. `tar.exe` i Windows 10 och tidiga Windows 11 är byggd utan bzip2 och försöker starta ett program `bzip2` som inte finns. På ägarens dator (bsdtar 3.8.9 med `bz2lib`) fungerade det, så felet syntes inte där. Uppgiften i beslutet från 2026-11-14 om att `tar.exe` klarar det gällde alltså bara nyare Windows. Meddelandet om diskutrymme var en gissning och stämde inte.
- **Beslut:**
  - **Egen uppackning** i `src/TarBz2.cs`: en bzip2-läsare (`BZip2Stream`, kontrollerar kontrollsumman för varje block och för hela arkivet) och en tar-uppackare (`TarBz2.ExtractTar`: filer och mappar, långa namn enligt ustar, pax och GNU; länkar hoppas över). `tar.exe` används inte längre, så det fungerar lika på alla Windows-versioner som kan köra programmet. Ingen NuGet och inget nytt verktyg att ladda ner.
  - **Skydd:** en post som pekar utanför målmappen (`..`, enhetsbokstav eller rot) avvisas. Arkivet är dessutom kontrollerat mot SHA-256 före uppackningen, som förut.
  - **Felmeddelandet** säger vad som hände (`Tools.UnpackMessage`): disken blev full (bara när Windows säger det), arkivet gick inte att läsa, eller filerna kunde inte skrivas (till exempel låsta av ett antivirusprogram). Hela felet står i loggen.
  - **Förloppet** visar "Packar upp … N %" under uppackningen, eftersom modellen tar en stund.
  - **Det gamla verktyget tas bort först när det nya är uppackat**, så att en misslyckad uppackning inte lämnar datorn utan verktyget.
- **Provat:** båda riktiga arkiven packades upp med den nya koden och jämfördes fil för fil (SHA-256) med det `tar.exe` hade packat upp: sherpa-onnx 31 av 31 filer på 2,5 s, modellen 9 av 9 filer (670 MB) på 34 s. `Tools.Download` hämtade och packade upp sherpa-onnx hela vägen, och `sherpa-onnx-offline.exe` startar. Inte provat på en dator med Windows 10: koden använder inget ur Windows utöver .NET Framework, så Windows-versionen ska inte spela någon roll.
- **Test:** 310 av 310 kontroller (12 nya: ett litet arkiv med flera block, löplängder, tom fil och långt filnamn; ändrat, avkortat och främmande arkiv avvisas; pax- och GNU-namn; poster utanför mappen avvisas; felmeddelandet).
- **Product-check:** Claude granskade själv. Inget blockerande. Uppackningen går att avbryta som förut.

## 2026-11-17 – 2.4.33: Nyheter och versionskontrollen fungerar också när GitHubs API säger nej
- **Område:** drift / GUI
- **Vad som hände (ägaren):** "jag får inte upp att en ny version finns samt jag kan inte läsa nyheter. varför?", med en skärmbild av rutan "Nyheterna gick inte att hämta. Kontrollera att datorn har internet".
- **Orsak:** GitHubs API svarar bara på 60 frågor i timmen per nätverksadress utan inloggning. Claude hade frågat API:et var 15:e sekund medan körningarna hos GitHub väntades in, så gränsen var nådd för ägarens adress. Datorn hade internet: meddelandet var missvisande. Samma sak kan hända vänner som delar nätverksadress med många andra.
- **Beslut:**
  - **Reservväg:** svarar API:et inte, eller går svaret inte att tolka, hämtas releasernas flöde på github.com (`…/releases.atom`, `UpdateCheck.ParseFeed`). Det har ingen sådan gräns och ger samma uppgifter: version, text och adressen till exe-filen (som alltid heter `TextSync-<version>.exe` under taggen). Flödet har de senaste releaserna, färre än API:ets 30.
  - **Meddelandet** säger nu "gick inte att hämta just nu … eller försök igen om en stund".
  - **Arbetssätt:** vänta in en release med `git ls-remote --tags origin`, inte med upprepade frågor till API:et (står i `docs/operations.md`).
- **Provat:** med API:et spärrat för adressen hämtade programmets `UpdateCheck.Fetch` fyra releaser (2.4.32, 2.4.27, 2.4.26, 2.4.25) med text och rätt adresser.
- **Test:** 298 av 298 kontroller (1 ny: flödet ger version, adress och text utan HTML, och en sida som inte är ett flöde ger en tom lista).
- **Product-check:** Claude granskade själv. Inget blockerande: samma uppgifter skickas som förut (`TextSync/<version>` som User-Agent), nu ibland också till github.com.

## 2026-11-17 – 2.4.32: Inställningar räknar ramen rätt på en skärm som är mindre än dialogen
- **Område:** GUI / test / drift
- **Vad anmärkningarna från 2.4.31 visade:** hos GitHub (skärm 1024 × 768, största fönster 1044 × 788) föll båda kontrollerna för Inställningar. Dialogen blev 774 punkter hög när arbetsytan sades vara 560.
- **Orsak:** `SettingsDialog.FitTo` räknade ramen och titelraden som `Height − ClientSize.Height`. Innan fönstret har visats kapar Windows `Height` till det största tillåtna fönstret utan att `ClientSize` följer med, så skillnaden blev negativ (−159) och dialogen fick för mycket höjd. Slutsatsen i 2.4.30 (att bara testet var fel) stämde alltså inte: uträkningen var fel på en skärm som är mindre än hela dialogen, vilket är just det fall ändringen var till för. När dialogen visas i programmet har fönstret redan skapats, och då stämmer måtten troligen, men det är inte provat på en så liten skärm.
- **Beslut:** ramen räknas ur fönstrets stil (`SizeFromClientSize`), och dialogen begär aldrig mer än arbetsytan eller det största fönster Windows tillåter (`SystemInformation.MaxWindowTrackSize`). Konstruktorn sätter storleken med samma metod.
- **2.4.28–2.4.31 släpptes aldrig** hos GitHub. Allt i dem följer med i 2.4.32.
- **Test:** 297 av 297 kontroller på datorn. Hos GitHub: se taggen `v2.4.32`.
- **Product-check:** Claude granskade själv. Inget blockerande.

## 2026-11-17 – 2.4.31: Testerna säger hos GitHub vilken kontroll som föll
- **Område:** test / drift
- **Vad som hände:** också 2.4.30 föll hos GitHub i "Bygg och testa", fast testet för Inställningar hade rättats. På datorn går alla kontroller igenom, även med engelsk kultur. Slutsatsen i 2.4.30 om orsaken var alltså fel eller ofullständig, och loggen hos GitHub går inte att läsa utan inloggning.
- **Beslut:** när testerna körs hos GitHub (`GITHUB_ACTIONS=true`) skriver `Check` varje misslyckad kontroll som en anmärkning (`::error::`), och `build.ps1` gör samma sak om `Tests` kastar ett undantag. Anmärkningar går att läsa utan inloggning: `https://api.github.com/repos/ValpenMrT/Text-Sync/check-runs/<jobbets id>/annotations`. Testet för Inställningar skriver också måtten det såg. På datorn skrivs ingenting nytt.
- **Inget är ändrat i programmet** utom versionen.
- **Test:** 297 av 297 kontroller på datorn.
- **Product-check:** Claude granskade själv (bara test och bygge). Inget blockerande.

## 2026-11-17 – 2.4.30: Programmet visar vad som är nytt, och 2.4.28 och 2.4.29 släpptes aldrig
- **Område:** GUI / drift
- **Önskemål (ägaren):** punkt 11 i Claudes lista, och: "Det är ett måste att se vad som är nytt i senaste versionen".
- **Beslut:**
  - **Bannern om ny version** har en rad till: "Nytt i X:" och första raden av det som är ändrat i den senaste versionen. Har man hoppat över flera versioner står det också. Länken **Vad är nytt?** öppnar fönstret Nyheter. Ladda ner och Inte nu är som förut.
  - **Fönstret Nyheter** (`NewsDialog.cs`) visar vad som är ändrat i varje version, den nyaste först, för de 30 senaste releaserna. Nyare versioner än den egna är märkta "(ny)", den egna "(den du har)". Finns en nyare version har fönstret knappen **Ladda ner X**. Texten går att kopiera.
  - **Länken Nyheter** längst ner till höger, bredvid Hjälp, öppnar samma fönster när som helst, också när man har den senaste versionen (Claudes val: då går det att se vad som var nytt i versionen man just hämtade).
  - **Texten** är releasens text hos GitHub, alltså commit-meddelandet, utan den fasta inledningen, versionsnumret och raden Co-Authored-By (`UpdateCheck.CleanNotes`). Därför står det nu i `CLAUDE.md` och `docs/operations.md` att commit-meddelandet ska skrivas för användarna.
  - **Hämtningen:** vid start hämtas listan över releaser (`api.github.com/repos/ValpenMrT/Text-Sync/releases?per_page=30`) i stället för bara den senaste. Samma uppgifter skickas som förut (`TextSync/<version>` som User-Agent, inget om filerna). Gick det inte vid start görs ett nytt försök när Nyheter öppnas, och går det inte då heller säger programmet det och visar adressen.
  - **Ladda ner** öppnar som förut bara en exe-fil bland projektets egna releaser.
- **2.4.28 och 2.4.29 släpptes aldrig hos GitHub.** Testerna föll där i steget "Bygg och testa". Orsak (Claudes slutsats, loggen går inte att läsa utan inloggning): testet för Inställningar från 2.4.28 förutsatte att dialogen (986 punkter hög) ryms på skärmen, och GitHubs maskiner har 1024 × 768. Windows låter inte ett fönster bli större än skärmen. Felet låg i testet: det tar nu hänsyn till skärmens storlek. Ändringarna i 2.4.28 och 2.4.29 följer med i 2.4.30.
- **Provat:** ett provbygge som version 2.4.20 kördes i samma process mot de riktiga releaserna: bannern visade "Det finns en ny version av Text Sync: 2.4.27. Du har 2.4.20.", raden "Nytt i 2.4.27: Undertexter i formaten ASS, SSA och VTT går att läsa in" och att två versioner var överhoppade. Fönstret Nyheter visade 2.4.27, 2.4.26 och 2.4.25 med text och knappen Ladda ner 2.4.27. Skärmbilder granskade i mörkt läge.
- **Test:** 297 av 297 kontroller (5 nya: listan över releaser, adressen som laddas ner, texten, märkningen av versioner, första raden och otolkbara svar).
- **Ej provat:** klick på länkarna och knappen, utan nät, ljust läge.
- **Product-check:** Claude granskade själv. Inget blockerande: inget nytt skickas, texten visas som vanlig text, och utan nät fungerar programmet som förut. Kan vänta: äldre versioners texter är skrivna för utvecklare ("Release-steget hos GitHub körs i PowerShell 7").

## 2026-11-17 – 2.4.29: Listan syns också i ett litet fönster
- **Område:** GUI
- **Önskemål (ägaren):** punkt 2 i Claudes lista: i det minsta fönstret (940 × 600 vid 100 %, till exempel en bärbar dator med 1920 × 1200 och 200 % skalning) syntes ingenting av listan efter en synk.
- **Mätt före:** listan fick höjden 0. Rubrik, rutorna för filerna, raden med Synka och resultatet tog 418 av 561 punkter, och tidslinjen resten.
- **Beslut:**
  - **Tidslinjen göms** när höjden inte räcker till både den och listan. Den kommer tillbaka när fönstret görs större.
  - **Listan får alltid minst ungefär åtta rader.** Räcker fönstret inte ens till det blir innehållet högre än fönstret, och då rullar det (en rullist till höger). När resultatet visas första gången rullas det fram, så att beskedet och listan syns.
  - **Raden med Spara SRT…, Lägg in i MKV…, Extra justering, Språkkod och Hjälp** ligger utanför det som rullar och syns alltid.
  - **Textkolumnerna i listan** får vara 120 punkter smala (förut 150), så att listan inte får en vågrät rullist i det minsta fönstret.
- **Teknik:** `root` ligger i en `Panel` med `AutoScroll` (`scroller`), och raden med Spara i en egen panel under (`foot`). `fitList` i `MainForm.cs` sätter roots storlek efter fönstret, med regeln i `MainForm.FitHeight`.
- **Claudes val:** att göra rutorna för filerna mindre i ett litet fönster hade krävt en egen, tätare uppställning. Rullningen ändrar ingenting i ett fönster som är stort nog.
- **Provat:** fönstret kört i samma process (utan klick) med en synkad text. 940 × 600: 8 rader i listan, tidslinjen gömd, Spara synlig. Med Detaljer öppet: Detaljer syns, listan nås med rullisten. 1080 × 1000: 20 rader och tidslinjen, som förut. Skärmbilder granskade i mörkt läge.
- **Test:** 292 av 292 kontroller (1 ny: regeln för när tidslinjen göms och när innehållet rullar, också vid 200 %).
- **Ej provat:** en riktig skärm med 200 % skalning, 125 % och 150 %, mushjulet över det som rullar, och ljust läge.
- **Product-check:** Claude granskade själv. Inget blockerande: allt går att nå, och Spara syns alltid. Kan vänta: med Detaljer öppet i det minsta fönstret får man rulla för att se listan.

## 2026-11-17 – 2.4.28: Dialogen Inställningar får plats på en liten skärm
- **Område:** GUI
- **Önskemål (ägaren):** punkt 1 i Claudes lista: dialogen var cirka 980 bildpunkter hög vid 100 %, så på en bärbar dator nådde man inte OK.
- **Beslut:** dialogen blir aldrig högre eller bredare än skärmens arbetsyta (`SettingsDialog.FitTo`, anropas när dialogen visas). Ryms inte allt rullar inställningarna, och **OK** och **Avbryt** ligger i en egen rad längst ner som alltid syns. På en stor skärm ser dialogen ut som förut.
- **Claudes val:** rullning i stället för flikar eller två kolumner. Flikar ritas ljusa av Windows i mörkt läge, och två kolumner blir bredare än en skärm med 200 % skalning. Rullningen fungerar på alla skärmar utan att något flyttas.
- **Mushjulet över en lista** (Utseende, Text ur ljudet, SRT-filen sparas för) bläddrar i dialogen i stället för att byta val i listan. Rullisten följer mörkt läge (`Theme.Apply`).
- **Provat:** dialogen ritad till en bild i samma process, mörkt läge, arbetsyta 960 × 560: 605 × 560, rullist till höger, OK och Avbryt synliga.
- **Test:** 291 av 291 kontroller (2 nya: stor skärm utan rullning, liten skärm med rullning och OK synlig).
- **Ej provat:** med klick och mushjul, och vid 200 % skalning på en riktig bärbar dator.
- **Product-check:** Claude granskade själv (liten ändring). Inget blockerande. Tab flyttar till en inställning utanför bild och rullar dit.

## 2026-11-17 – 2.4.27: Undertexter i formaten ASS, SSA och VTT går att läsa in
- **Område:** inläsning / GUI / Hel säsong
- **Önskemål (ägaren):** "fixa punkt 1, 2, 7 samt 11", efter Claudes lista över det som saknas. Punkt 7: bara SRT gick att läsa in, och ASS, SSA och VTT är vanliga på undertextsajter.
- **Beslut:**
  - **Formatet känns igen på innehållet**, inte på filändelsen (`Srt.DetectFormat` i `Engine.cs`): en fil som börjar med `WEBVTT` är WebVTT, och en fil med `[Script Info]` eller `[Events]` och rader som börjar med `Dialogue:` är ASS/SSA. Har filen tidrader med `-->` är den en SRT, vad texten än innehåller. Alla ställen som läser en undertext går genom `Srt.Parse`, så formaten fungerar i ruta 1, ruta 2, som originaltext och i Hel säsong.
  - **ASS och SSA:** raderna `Dialogue:` under `[Events]`, med fältens ordning ur raden `Format:`. Kursiv, fetstil, understruken och genomstruken blir `<i>`, `<b>`, `<u>`, `<s>`, och `{\an8}` (text överst) står kvar. Typsnitt, färg, plats och toning tas bort. Kommentarer, ritade figurer (`{\p1}`) och rader som står två gånger med samma tid och text tas inte med.
  - **WebVTT:** tider utan timmar, inställningar efter tiden, `NOTE`, `STYLE` och `REGION` hoppas över, liksom namnet på raden före tiden. `<v>`, `<c>`, `<lang>`, `<ruby>` och tidskoder inuti raden tas bort.
  - **Det som sparas är alltid SRT** (Claudes val: spelarna hittar `Filmnamn.sv.srt`, och allt i programmet arbetar med SRT-rader). Raden under filnamnet i ruta 2 säger "Sparas som SRT: typsnitt, färger och placering följer inte med."
  - **Filväljarna och dra-och-släpp** tar `.srt`, `.ass`, `.ssa` och `.vtt` (`Srt.IsSubFile`). Texterna i fönstret säger "undertext" i stället för "SRT" där en fil väljs.
- **Ej gjort:** `.sub` (MicroDVD, behöver bildfrekvensen) och `.smi`. Karaoke och fansubbar med många skyltar ger många rader som ligger ovanpå varandra.
- **Test:** 289 av 289 kontroller (11 nya: ASS med koder, kommentarer och dubbletter, SSA med egen fältordning, WebVTT, en SRT som liknar de andra formaten, ASS-fil i Windows-1252, dra-och-släpp, Hel säsong, beskedet i ruta 2).
- **Ej provat:** en riktig ASS- eller VTT-fil från en undertextsajt, och i fönstret med klick.
- **Product-check:** Claude granskade själv (utbyggnad av inläsningen, inget sparas på nytt sätt). Inget blockerande: originalfilen ändras aldrig, och efter Spara SRT… säger programmet att den gamla filen ligger kvar. Kan vänta: se `docs/next.md`.

## 2026-11-14 – 2.4.26: Programmet säger till när det finns en ny version på GitHub
- **Område:** GUI / drift
- **Önskemål (ägaren):** "varje gång man startar text sync så kontrollerar den om det finns en ny version på github … om det finns en ny version gör en banner som informerar om detta", och "att användaren kan klicka på den och ladda ner senaste".
- **Beslut:** när fönstret har visats frågar programmet i bakgrunden GitHub efter den senaste releasen (`UpdateCheck.CheckNewer`, `api.github.com/repos/ValpenMrT/Text-Sync/releases/latest`, 10 s tidsgräns). Är den nyare än `Program.Version` visas en rad under rutorna för filerna: "Det finns en ny version av Text Sync: X. Du har Y." med länkarna **Ladda ner** och **Inte nu**.
- **Ladda ner** öppnar exe-filen i releasen i webbläsaren, som laddar ner den. Programmet laddar inte ner och byter inte ut sig självt: filen är osignerad, och användaren ska se Windows-varningen och själv välja. Bara adresser under projektets egna releaser öppnas. Hittas ingen exe-fil öppnas sidan med den senaste releasen.
- **Inte nu** döljer raden tills nästa start. Ingen inställning för att stänga av kontrollen (ägaren bad om kontroll vid varje start).
- **Utan nät eller vid fel:** ingenting visas, och det står en rad i loggen. Programmet startar lika fort som förut.
- **Vad som skickas:** en fråga till GitHub med `TextSync/<version>` som User-Agent. Inget om filerna. Står i `docs/faq.md`.
- **Förutsättning:** repot är publikt (kontrollerat 2026-11-14). Görs det privat igen svarar GitHub 404, och då visas ingen banner.
- **Provat:** en provbyggd version 2.4.1 kördes i samma process: bannern visades med "2.4.25. Du har 2.4.1." och båda länkarna, i mörkt läge. Klicket på Ladda ner provades inte (inga klick skickas i test).
- **Test:** 278 av 278 kontroller (4 nya: svaret tolkas, adress utanför projektets releaser används inte, otolkbart svar ger ingen banner, versionsjämförelsen).
- **Product-check:** Claude granskade själv. Inget blockerande. Bör: säg i överlämningen att den gamla filen ska tas bort (står i tipsrutan och FAQ). Kan vänta: visa vad som är nytt i versionen.

## 2026-11-14 – 2.4.25: Release-steget hos GitHub körs i PowerShell 7
- **Område:** drift
- **Vad som hände:** i 2.4.24 gick testerna igenom hos GitHub, men steget som skapar releasen föll med ett tolkningsfel ("Unexpected token 'ndrat'").
- **Orsak:** GitHub sparar stegets skript som UTF-8 utan BOM, och Windows PowerShell 5.1 läser då å, ä och ö fel. Andra byten i ett Ä blir ett citattecken, som avslutade strängen mitt i.
- **Beslut:** release-steget körs med `shell: pwsh` (PowerShell 7), som läser UTF-8. Byggsteget är kvar i Windows PowerShell, samma som på datorn.
- **Test:** 274 av 274 kontroller på datorn. Release-steget går bara att prova hos GitHub.
- **Product-check:** Claude granskade själv (bara workflow-filen ändrad). Inget blockerande.

## 2026-11-14 – 2.4.24: Testerna går igenom också när arbetsmappen har en kort sökväg, som hos GitHub
- **Område:** test / drift
- **Vad som hände:** första körningen hos GitHub (2.4.23) föll med "3 av 268 kontroller MISSLYCKADES", så ingen release skapades. På datorn gick alla 274 igenom.
- **Orsak:** hos GitHub är `%TEMP%` en kort sökväg (`C:\Users\RUNNER~1\AppData\Local\Temp`). Programmet gör om sökvägar med `Path.GetFullPath` (`Season.cs`), som skriver ut det långa namnet (`runneradmin`). Tre kontroller i Hel säsong och Återställning jämför programmets sökvägar med testets egna, och då skilde de sig fast de pekar på samma fil. Felet låg i testet, inte i programmet: en användare ser ingen skillnad.
- **Beslut:** `Tests.Main` gör om arbetsmappen med `Path.GetFullPath` innan den används.
- **Provat och uteslutet på vägen:** engelsk kultur (en-US), tom inställningsmapp och inga nedladdade verktyg. Alla kontroller gick igenom i de fallen.
- **Test:** felet återskapades på datorn med en kort sökväg som arbetsmapp (samma tre kontroller föll) och är borta efter ändringen. 274 av 274 kontroller med `build.ps1 -Test`.
- **Product-check:** Claude granskade själv (bara testet ändrat). Inget blockerande.

## 2026-11-14 – 2.4.23: Projektet pushas till GitHub, och varje push släpper exe-filen som en release
- **Område:** drift
- **Önskemål (ägaren):** "kan du pusha detta projekt vid varje commit till https://github.com/ValpenMrT/Text-Sync.git, se även till att en exe byggs och släpps som en release (Tag), behåll versionsnummer i filnamnet, github action". Sedan: "sätt mitt namn och epost som anonym för git global och fixa tidigare commit".
- **Beslut 1, push:** `origin` är https://github.com/ValpenMrT/Text-Sync.git, och Claude pushar `main` efter varje commit (står i `CLAUDE.md`). Ingen git-krok: en krok checkas inte in och skulle pusha även för en annan session mitt i dess arbete.
- **Beslut 2, release:** `.github/workflows/release.yml` kör `build.ps1 -Test` på `windows-latest` vid varje push till `main` och släpper `Build\TextSync-<version>.exe` med taggen `v<version>` och namnet "Text Sync <version>". Samma byggskript som på datorn, så filnamnet med versionen är detsamma. Misslyckas testerna släpps inget. Finns taggen redan släpps inget.
- **Beslut 3, texten i releasen:** en fast rad om hur filen startas och om Windows-varningen (samma ord som snabbstarten), sedan commit-meddelandet. Den som laddar ner har ingen hjälpfil och når inte hjälpen i programmet förrän det har startat.
- **Beslut 4, identitet:** alla commits har författaren `ValpenMrT` med GitHubs noreply-adress, också de 52 tidigare (historiken skrevs om före första pushen, alla commit-id:n är nya). Ägarens förnamn byttes i `LICENSE` (nu `ValpenMrT`) och i en sökväg i den här loggen (nu `%USERPROFILE%`), i alla versioner av filerna. Ägaren valde detta framför en helt anonym adress, så att commits visas på kontot.
- **Följd för utdelningen:** en exe-fil från webben märks som hämtad från internet. SmartScreen-varningen visas då oftare än från USB, och Smart App Control kan blockera filen helt. USB-vägen finns kvar. Står i `docs/operations.md` och `README.md`.
- **Ej gjort:** signering (oförändrat beslut). Ingen release för äldre versioner. Pushas flera commits på en gång släpps bara den senaste.
- **Test:** 274 av 274 kontroller på datorn (inga nya: inget i programmet är ändrat utom versionen). Efter omskrivningen jämfördes varje commit med originalet: bara de två raderna skiljer, datum och meddelanden är lika, och varken namnet eller e-postadressen finns kvar i någon version av någon fil.
- **Product-check:** Claude granskade själv (drift, inget ändrat i fönstret). Inget blockerande. Inga hemligheter eller e-postadresser i det som pushas, och jobbet har bara rätten `contents: write`. Går ett jobb fel mejlar GitHub kontots ägare. Kan vänta: en sida för nedladdning som alltid pekar på senaste versionen (GitHub har redan `/releases/latest`).

## 2026-11-14 – 2.4.22: Rader vid en gräns mellan två avsnitt hamnar inte längre på en påhittad nivå, och Whisper-kontrollen prövas mot talet
- **Område:** synk
- **Önskemål (ägaren):** skärmklipp från Blacklist S01E05 (film utan textspår, separat engelsk SRT + Whisper-kontroll som referens): raderna vid 25:13–25:20 matchade inte referensen. "Kan du kolla om du kan fixa en bättre synkning."
- **Vad som var fel:** den svenska texten låg rätt. Det var referensen som låg fel. Whispers ordtider visar att "Something important came up" sägs 25:12,8–14,8, där den svenska raden stod. Tre engelska rader hade lagts 2,15 s för sent, och betydelsejämförelsen drog sedan en svensk rad efter dem.
- **Orsak 1, finjusteringen per rad (`SyncEngine.RefineCues`):** gränsen mellan två avsnitt (−5,5 s och −7,5 s) lades tre rader för tidigt, eftersom raderna låg i ett långt talblock och passade lika bra på båda sidor. Att lägga tillbaka dem kostade två byten, lika mycket som en tredje nivå, och en slumpträff mot en kort talbit vid 25:20,19 avgjorde.
- **Beslut 1:** vid en gräns mellan två avsnitt (mer än 0,5 s skillnad, `SegmentGap`) får raden utan kostnad behålla förra radens hela förskjutning. Att flytta gränsen kostar då ett byte, en tredje nivå fortfarande två.
- **Orsak 2, Whisper-kontrollen (`TextCheck.Check`):** Whisper klistrar ibland ihop ord över en paus. Vid 32:00–32:34 pekade ankarna därför 1,8 s fel, och fyra rader som låg rätt flyttades in i tystnad.
- **Beslut 2:** när taldetekteringens avsnitt finns (separat SRT på originalspråket) behålls en rättning bara om raderna passar talet bättre efteråt (`SyncEngine.CueScore`, samma mått som synken). Annars tas den tillbaka (`TextCheckResult.Rejected`), och rapporten räknar inte med den.
- **Provat och förkastat:**
  - Att räkna byten på radens hela förskjutning överallt, inte bara vid gränser: då kostar det att följa en långsam drift, och nya falska småstycken uppstod (tre rader +4,2 s vid 10:24 i S04E01 med ett klipp vid 20:00).
  - Att begränsa ett ords längd till 1 s i `TextCheck.Phrases` (Whisper låter sista ordet före en tystnad vara till nästa ord, t.ex. "Team," 25:19–25:43): rättade ett fall i S04E01 men gav 10 rader mer än 0,5 s fel i ett annat.
- **Mätt, S01E05:** originaltexten mot ljudet 6 avsnitt (förut 7, med det falska på −3,3 s), Whisper-kontrollen rättar inget (förut 9 rader i 3 avsnitt). Den svenska texten 6 avsnitt (förut 9), 97,2 % av radstarterna inom 0,5 s från en referensrad (förut 96,0 %). De 14 rader som ligger längre från är mest skyltar och eftertexter som saknas i den engelska texten.
- **Mätt, S04E01 (engelska spåret förstört på sex sätt, mot ljudet, facit = spåret):** rader mer än 0,5 s fel, förut → nu: orörd 0 → 0, bildfrekvens 0 → 0, klipp vid 20:00 2 → 0, 10–15 min +3 s 2 → 2, tre klipp 4 → 0, kort klipp på 40 s 10 → 10.
- **Test:** 274 av 274 kontroller (4 nya: gräns i tystnad efter ett långt talblock med två nivåskillnader, rättning som passar talet behålls, rättning som passar talet sämre tas tillbaka). Det första testet faller i 2.4.21 med samma fel som i filmen (tre rader +2,15 s).
- **Nytt felsökningsprogram:** `test/OrigRunDiag.cs` kör kedjan separat SRT → ljud → undertext mot riktiga filer. `PairDiag` tar också en SRT som referens.
- **Ej gjort:** spärren gäller inte valet "Spår N + Whisper-kontroll" (filmens eget textspår), eftersom taldetekteringen inte körs där. Ett kort klipp på 40 s mot ljud hittas fortfarande inte (10 rader 2,8 s fel i S04E01, oförändrat).
- **Ej provat:** i programmets fönster. Kedjan kördes med samma kod som fönstret anropar (`TextCheck.AlignToAudio`, `SyncEngine.Sync`, `Meaning.Apply`), men ägaren får bekräfta i listan.
- **Product-check:** Claude granskade själv (rättning i motorn, inget ändrat i fönstret). Inget blockerande. Bör: en tillbakatagen rättning skrivs nu i loggen. Kan vänta: se `docs/next.md`.

## 2026-11-14 – 2.4.21: Handen över klickbara delar är Windows egen, inte den lilla
- **Område:** GUI
- **Önskemål (ägaren):** "när man håller med muspekaren över tex 2 röda rader blir markören väldigt liten. Kan du fixa det"
- **Orsak:** `Cursors.Hand` i .NET Framework är en egen bild på 32 × 32 punkter som inte följer skärmens skalning eller pekarstorleken i Windows.
- **Beslut:** `Theme.Hand` laddar Windows egen hand (IDC_HAND) och används överallt där programmet visade handen: de klickbara rutorna, knapparna, play-knappen i listan och korten för filerna. Länkarna är nu `HandLink` (i `Theme.cs`), som byter LinkLabels lilla hand mot samma hand.
- **Provat:** `Theme.Hand` laddas och är en annan pekare än `Cursors.Hand`, och huvudfönstret går att skapa.
- **Test:** 270 av 270 kontroller (inga nya: pekarens utseende går inte att kontrollera i ett test).
- **Ej provat:** hur pekaren ser ut på skärmen. Claude kan inte se muspekaren, så ägaren får bekräfta.
- **Product-check:** Claude granskade själv (liten ändring). Inget blockerande.

## 2026-11-14 – 2.4.20: Klick på de färgade rutorna filtrerar listan, och markerade rader kan synkas om
- **Område:** GUI / synk
- **Önskemål (ägaren):** "kan du lägga till så man kan klicka på de färgade fyrkanterna för att visa endast de som det gäller utöver att man kan välja i listan. kan du även lägga till så man kan markera ett visst antal rader och välja att synka om bara de markerade med föreslagen radindelning."
- **Ägarens svar:** på frågan vad "synka om" ska göra valde ägaren **Synka om + radindelning** (raderna flyttas på nytt mot referensen och delas sedan som den), inte bara radindelningen.
- **Beslut, rutorna:**
  - Ett klick på **röda rader**, **förslag**, **bara i referensen** eller **✎ rättade rader** i resultatet ställer om Visa till bara de raderna. Ett klick till på samma ruta visar alla rader. Muspekaren blir en hand och tipsrutan säger det (`MainForm.ChipShows`).
  - **Nytt val i Visa:** "Bara grå rader (finns bara i referensen)", för rutan "bara i referensen".
  - **Bara röda rader** visar inte längre röda rader som har ett förslag. De är blå i listan och räknas som förslag, så nu stämmer antalet med rutan.
- **Beslut, synka om:**
  - **Synka om markerade rader** i högerklicksmenyn, och **Ctrl+R** i listan (`MainForm.ResyncSelected`, `LineAligner.Resync`).
  - **Tiderna:** varje stycke markerade rader i följd får en gemensam förskjutning, den som passar referensen bäst inom ±20 s (`LocalShift`). Måttet är synkmotorns: hälften tid med referenstext samtidigt, hälften radstarter på en referensstart. Stycket går aldrig in i raderna före och efter, och flyttas bara om det passar tydligt bättre (0,02).
  - **Radindelningen:** mot en text räknas förslagen (Dela?, Ihop?, Flytta?) fram för de flyttade raderna, och de som bara berör markerade rader godkänns direkt. Det görs även när rutan Föreslå radindelning inte är ikryssad, och även för förslag som har avvisats. Mot ljud flyttas bara tiderna.
  - **Ångra:** ett steg med Ctrl+Z. Ändras ingenting säger statusraden det, och inget ångra-steg skapas. Märket ⇄ försvinner från rader som flyttas.
- **Claudes val (ägaren angav inte):** kortkommandot Ctrl+R, gränsen ±20 s, att stycket inte får gå in i grannraderna, att även ✎-rutan är klickbar, och att ett klick till visar alla rader.
- **Provat:** i fönstret i samma process (utan klick eller tangenter) med testfilmen: klick på rutorna ger 2 röda, 155 förslag och 215 grå rader och tillbaka till alla. 12 rader som lades 1,5 s för sent flyttades tillbaka exakt (−1,500 s) och fick 6 delningar, Ctrl+Z ångrade, och en rad som låg rätt ändrades inte. Skärmbild granskad i mörkt läge.
- **Test:** 270 av 270 kontroller (6 nya: flytt med radindelning, orörda rader utanför markeringen, bara tider, rad som ligger rätt, trång plats, rader som inte står i följd).
- **Ej provat:** riktiga musklick på rutorna, högerklicksmenyn och Ctrl+R, synka om mot ljud i fönstret, och med extra justering inställd.
- **Product-check:** Claude granskade själv. Inget blockerande. Kan vänta (docs/next.md): rutorna går inte att nå med tangentbordet (Visa gör samma sak), och det syns inte på rutan vilken som är vald.

## 2026-11-14 – 2.4.19: Dela en rad för hand, där man själv väljer
- **Område:** GUI
- **Önskemål (ägaren):** "kan du lägga till att man manuellt kan markera en rad och välja var den ska delas."
- **Beslut:**
  - **Dela rad…** i högerklicksmenyn, och **Ctrl+D** i listan. Gäller en markerad egen rad med minst två ord. Grå rader och raderna "→ blir" går inte att dela, och statusraden säger varför.
  - **Dialogen** (`SplitDialog.cs`) visar radens text skrivskyddad. Man klickar i texten eller flyttar markören med piltangenterna. Under texten står hur rad 1 och rad 2 blir, med tider. Enter = Dela.
  - **Markören står från början** vid radbrytningen, annars efter . ? ! … närmast mitten, annars vid ordgränsen närmast mitten (`LineAligner.DefaultSplit`).
  - **Ett ord delas aldrig:** markören mitt i ett ord ger närmaste ordgräns (`SnapSplit`). Står den före första ordet eller efter sista är knappen Dela grå.
  - **Texten:** radbrytningarna behålls, och ett ensamt replikstreck tas bort, som för förslagen (`SplitAt`). Halva taggar lagas (`Markup.Fix`).
  - **Tiden:** rad 1 slutar och rad 2 börjar vid samma tid. Den uppskattas efter antalet bokstäver i delarna, med minst en halv sekund per del när raden är lång nog (`SplitTime`), och går att ändra i fältet "Rad 2 börjar". En tid som är skriven för hand följer inte längre markören.
  - **Ångra:** ett steg med Ctrl+Z, som andra ändringar. Märkena ✎ och ⇄ försvinner från de två delarna.
- **Claudes val (ägaren angav inte):** kortkommandot Ctrl+D, att texten inte går att ändra i dialogen (det görs med Ändra rad…), att ord inte kan delas, och att tiden uppskattas efter textens längd i stället för att frågas efter.
- **Provat:** dialogen körd inifrån PowerShell-processen (utan klick): delarna och tiderna följer markören, markören mitt i "orkar" delar före ordet, markören först i texten gör Dela grå, en tid utanför raden ger felmeddelande, och en giltig tid ger rätt delar. Dialogen ritad till en bild i ljust läge.
- **Test:** 264 av 264 kontroller (6 nya: markörens startläge, ordgräns, kanterna, tiden, delningen med taggar, mycket kort rad).
- **Ej provat:** riktiga klick och piltangenter i dialogen, att markören syns tydligt i den skrivskyddade rutan, mörkt läge, menyvalet och Ctrl+D i huvudfönstret, och delning med extra justering inställd.
- **Product-check:** Claude granskade själv (liten ändring). Inget blockerande. Kan vänta (docs/next.md): slå ihop rader för hand finns inte, och tiden är en uppskattning.

## 2026-11-14 – 2.4.18: Programmet säger till när den gamla filen ligger kvar, och visar den i mappen
- **Område:** GUI
- **Ägarens svar:** "ja fixa det", på frågan om programmet ska säga till efter sparandet att den gamla filen ligger kvar, med en länk som visar den i mappen.
- **Beslut:**
  - **Huvudfönstret:** efter Spara SRT… säger statusraden "Den gamla filen X ligger kvar, så spelaren visar båda texterna tills du tar bort den", och länken **Visa den gamla filen** visas bredvid Visa i mappen. Den gamla filen är den med det önskade namnet (`Film.sv.srt` när den nya blev `Film.synkad.sv.srt`), annars den osynkade filen om den ligger bredvid filmen och heter som den (`MainForm.OldFileBeside`). Länken döljs tillsammans med Visa i mappen.
  - **Hel säsong:** raden säger "…– sparad, gamla filen kvar", och knappen **Visa gamla filen** bland knapparna för markerat avsnitt visar filen i mappen. Förklaringen överst säger att en fil som finns aldrig skrivs över.
  - **Programmet tar aldrig bort den gamla filen.** Användaren gör det själv i Utforskaren.
- **Provat:** fönstret Hel säsong ritat till en bild (samma process, utan klick): knappen får plats på raden och är grå utan markerat avsnitt.
- **Test:** 258 av 258 kontroller (1 ny: vilken gammal fil som pekas ut, och att ingen pekas ut när filerna ligger i olika mappar).
- **Ej provat:** länken och knappen med klick, och statusradens längd i ett smalt fönster.
- **Product-check:** Claude granskade själv (liten ändring). Inget blockerande.

## 2026-11-14 – 2.4.17: Programmet skriver aldrig över en fil, och Parakeet är förvalt
- **Område:** GUI / data / Hel säsong
- **Ägarens svar:** (1) Parakeet ska vara förvalt. (2) "Ja, inget får skrivas över", på frågan om det också ska gälla en synkad text och Hel säsong.
- **Beslut, överskrivning.** Ersätter beslutet 2026-11-09 om att skriva över med en kopia i "Text Sync original", och beslutet 2026-11-11 om att Hel säsong skriver över med Återställ….
  - **Ett ledigt namn föreslås alltid** (`MainForm.FreePath`): `Film.sv.srt`, annars `Film.synkad.sv.srt`, `Film.synkad2.sv.srt` och så vidare. Språkkoden står sist, så att spelare känner igen språket. `Namn.synkad.srt` blir `Namn.synkad2.srt`. Texter ur ljudet har märket "whisper" som förut.
  - **Alla dialoger Spara** (`AskNewFile`): Spara SRT…, Spara synkad originaltext…, Spara igenkänd text… och Lägg in i MKV…. Väljer man en fil som finns säger programmet "Text Sync skriver aldrig över en fil" och visar dialogen igen. Lägg in i MKV… tog förut bort en befintlig fil: nu föreslås "Film (Text Sync 2).mkv".
  - **Hel säsong** (`SeasonItem.FreeOutputPath`): finns `Film.sv.srt` redan sparas avsnittet som `Film.synkad.sv.srt`. Raden säger "Väntar – sparas med nytt namn" före synken, och tipsrutan säger efteråt att filen inte skrevs över. Ingen kopia läggs i "Text Sync original". Återställ… tar bort det som sparades.
  - **Redan synkad:** programmet känner igen sin egen sparade fil också under namnen med ".synkad" (`SavedCandidates`), och väljer dem inte som undertext att synka när mappen dras in igen (`IsSynced`).
- **Följd som ägaren bör känna till** (Claude frågade inte om den innan): den gamla, osynkade filen ligger kvar bredvid filmen. Spelare visar då två svenska texter, och användaren måste själv välja den med "synkad" i namnet eller ta bort den gamla. Synkas samma avsnitt flera gånger blir det flera filer.
- **Beslut, Parakeet:** `textengine` är `parakeet` när inget är sparat. Valet i Inställningar heter nu "Parakeet – snabb utan grafikkort, 25 europeiska språk (rekommenderas)". Whisper väljs för språk som Parakeet inte klarar.
- **Test:** 257 av 257 kontroller (4 nya: lediga namn, egna synkade texter väljs inte som mål, Hel säsong skriver inte över, mappen dragen in igen). Säsongstesterna som byggde på överskrivning är omskrivna.
- **Ej provat:** dialogerna med klick, fönstret Hel säsong med en riktig säsong (raden "sparas med nytt namn", Redan synkad efter omstart), en säsong som synkades med en äldre version och återställs nu.
- **Product-check:** Claude granskade själv. Inget blockerande: ändringen gör programmet försiktigare. Bör (docs/next.md): säg tydligare i huvudfönstret efter Spara att den gamla filen ligger kvar; `SaveWithBackup` och `WriteSafely` kan fortfarande skriva över om de anropas med en fil som finns, men ingen väg i gränssnittet gör det längre.

## 2026-11-14 – 2.4.16: Parakeet som alternativ till Whisper för text ur ljudet
- **Område:** Synk / GUI / verktyg
- **Önskemål (ägaren):** "lägg gärna till nvidia parakeet som alternativ", och efter att körningen stoppats av behörighetsskyddet: "ja fortsätt med parakeet".
- **Beslut:**
  - **Val i Inställningar**, under den nya rubriken Text ur ljudet: "Text ur ljudet skrivs med" Whisper (förvalt) eller Parakeet. Sparas som `textengine`. Valet gäller länken "Skapa text ur ljudet…" och Ljud C.
  - **Whisper är kvar som förval** (Claudes val: ägaren bad om ett alternativ, och bara ett avsnitt är mätt). Mätningen talar för Parakeet, särskilt utan grafikkort. Fråga till ägaren om förvalet ska bytas.
  - **Verktyg:** sherpa-onnx 2.0.1 (25 MB) och modellen Parakeet TDT 0.6b v3 int8 (487 MB hämtat, cirka 670 MB uppackat), med fasta URL:er och SHA-256 som de andra verktygen. De är `.tar.bz2` och packas upp med `tar.exe` ur Windows (`Tools.Untar`). Programmet frågar före nedladdningen.
  - **Så körs den** (`Audio.GetParakeetWords`): ljudet (mittkanalen) delas i bitar om högst 20 s med snitten mitt i tystnader enligt taldetekteringen (A). Bitar helt utan tal hoppas över. `sherpa-onnx-offline.exe` körs på processorn med 24 bitar per körning, så att förloppet syns och Avbryt går fort. Varje bit ger orddelar med tider, som sätts ihop till ord.
  - **Språket** säger Parakeet inte. Det gissas ur texten med vanliga småord (engelska, svenska, norska, danska, tyska, franska, spanska). Går det inte att avgöra blir språkkoden `und`.
  - **Radindelningen** är densamma som för Whisper (`Subtitler`), men utan flytten mot taldetekteringen och utan försprång, eftersom Parakeets ordtider redan stämmer.
- **Mätt mot Blacklist S04E01** (filmens engelska textspår som facit, `test/SubDiag.cs`):

  | | Parakeet | Whisper |
  |---|---|---|
  | Ord | 3 590 | 3 412 |
  | Rader | 405 | 453 |
  | Radstart inom 0,5 s från facit | 81,5 % | 66 % |
  | Svensk text synkad mot texten: medianfel | 76 ms | 83 ms |
  | … inom 0,5 s | 97 % | 92 % |
  | … rader över 1 s fel | 6 (största 1,05 s) | 18 |
  | Tid för avsnittet | 157–197 s på processorn | 64 s på RTX A2000 |

  A+B som jämförelse: 182 ms, 96 %, 12 rader. Parakeet hörde "He's a cop.", som Whisper missade. Namn blir fel i båda ("Ruddington", "Keene").
- **Provat och taget tillbaka:** (1) flytten mot taldetekteringen (`SnapToSpeech`) gav sämre radstarter för Parakeet (73 % mot 82 % inom 0,5 s), (2) att klippa bort tystnaden runt talet i varje bit gav färre ord (3 524) och en rad 22 s fel, utan att gå fortare.
- **Provat i fönstret** (samma process, utan klick): Skapa text ur ljudet med Parakeet gav 405 rader, språkkod en, 5 röda rader. Dialogen Inställningar granskad på skärmbild. Frågan om osparad text (2.4.14) visades när skriptet bytte i listan Referens.
- **Test:** 253 av 253 kontroller (4 nya: orddelar till ord, undertext utan flytt, bitar om högst 20 s, språkgissning).
- **Ej provat:** andra språk än engelska, nedladdningsfrågan i fönstret (verktygen hämtades med `test/ToolsDl.cs`, samma nedladdningskod), Avbryt under Parakeet, en dator med Smart App Control som blockerar sherpa-onnx, Ljud C med Parakeet i fönstret (bara mätt).
- **Product-check:** Claude granskade själv; den oberoende granskningen gjordes för text ur ljudet i 2.4.13. Inget blockerande. Kan vänta (docs/next.md): dialogen Inställningar är 980 bildpunkter hög, ljudet läses ur filmen två gånger, beskedstexten "Windows stoppade verktyget" nämner ljudsynk.

## 2026-11-13 – 2.4.15: En text ur ljudet skriver aldrig över en fil. Parakeet påbörjad, inte inbyggd
- **Område:** GUI / Synk
- **Ägarens svar:** "så får programmet aldrig skriva över något", på frågan om den skapade texten får skriva över en befintlig `Film.en.srt`. Och: "lägg gärna till nvidia parakeet som alternativ".
- **Beslut, överskrivning:**
  - När en text som skapades ur ljudet sparas (Spara SRT…) föreslås ett ledigt namn: `Film.en.srt`, annars `Film.whisper.en.srt`, `Film.whisper2.en.srt` och så vidare (`MainForm.FreeTextPath`). Språkkoden står sist, så att spelare känner igen språket.
  - Väljer man ändå en fil som finns säger programmet att den inte skrivs över, och dialogen visas igen.
  - Samma sak gäller **Spara igenkänd text…**.
  - **Claudes tolkning:** svaret gäller texter ur ljudet, som frågan handlade om. Spara SRT… för en synkad text skriver fortfarande över efter Windows fråga, med en kopia i mappen "Text Sync original" (beslut 2026-11-09), och Hel säsong skriver över med Återställ…. Fråga till ägaren om det också ska ändras.
- **Parakeet (inte inbyggd):**
  - Undersökt: sherpa-onnx 2.0.1 för Windows (`…win-x64-shared-MT-Release-no-tts.tar.bz2`, 24 MB, bara processorn) och modellen `sherpa-onnx-nemo-parakeet-tdt-0.6b-v3-int8` (465 MB hämtad, 640 MB uppackad, 25 europeiska språk, däribland svenska). Kontrollsummor står i docs/next.md. Paketen är `.tar.bz2`, som .NET Framework inte kan packa upp. Windows egen `tar.exe` klarar det.
  - Provat på fyra minuter ur Blacklist S04E01 med `sherpa-onnx-vad-with-offline-asr.exe`: 13 s på processorn med fyra trådar (ungefär 2,5 min för ett avsnitt, utan grafikkort). Texten har versaler och skiljetecken utan inledande text, och "He's a cop.", som Whisper missade, kom med.
  - **Det som saknas:** det programmet skriver bara ut en tid per talavsnitt (upp till 33 s långa), inte per ord. Tider per ord ges av `sherpa-onnx-offline.exe`, som behöver ljudet i korta bitar. Den körningen stoppades av behörighetsskyddet i Claudes miljö, så utdataformatet är inte kontrollerat och inget är mätt mot facit.
- **Test:** 249 av 249 kontroller (1 ny: det föreslagna filnamnet är ledigt).
- **Ej provat:** dialogen Spara med klick.
- **Product-check:** Claude granskade själv (liten ändring). Inget blockerande.

## 2026-11-13 – 2.4.14: Ljud C använder den rättade och sparade texten, och programmet frågar innan en osparad text ur ljudet försvinner
- **Område:** GUI / Synk
- **Ägarens svar** på frågorna efter 2.4.13: (1) "Använd den som är rättad och sparad", (2) "Ja fråga", (3) text ur ljudet behövs inte i Hel säsong.
- **Beslut:**
  - **Sparad text:** när en text som skapades ur ljudet sparas med Spara SRT… antecknar programmet var den sparades, per film och ljudspår (`Audio.RememberSavedText`, en liten fil i cachen). Ljud C läser då den filen i stället för att bygga texten av Whispers ord. Under Detaljer står "Referens: din sparade text ur ljudet, filnamn". Finns filen inte längre används Whispers text som förut. Whisper behöver då inte köras alls.
  - **Fråga före förlust:** ligger en osparad text ur ljudet i ruta 2 frågar programmet innan den försvinner: vid annat val i listan Referens eller Ljudspår, ny film i ruta 1 och ny fil i ruta 2. Knapparna är "Fortsätt utan att spara" och "Avbryt". Vid Avbryt ställs valet i listan tillbaka.
  - **Hel säsong:** text ur ljudet och Ljud C byggs inte in där.
- **Provat i fönstret** (samma process, utan klick, Blacklist S04E01 med den svenska SRT-filen): Ljud C med Whispers text och med en sparad text gav samma resultat, och referensraden visar vilken som användes. Beskedet blev **Kontrollera** (91,8 % av raderna har referenstext samtidigt), eftersom Whisper missar en del repliker. Mot filmens riktiga textspår blir det Bra.
- **Test:** 248 av 248 kontroller (1 ny: den sparade texten koms ihåg per film och ljudspår och glöms när filen är borttagen).
- **Ej provat:** frågerutan med klick (den går inte att visa utan klick), och hela vägen Skapa text → rätta → Spara SRT… → Ljud C med riktiga klick.
- **Product-check:** Claude granskade själv (liten ändring efter ägarens svar). Kan vänta: frågan ställs bara för text ur ljudet, inte för andra osparade ändringar (äldre fråga i docs/next.md); en sparad text som sedan ändras i ett annat program används som den är.

## 2026-11-13 – 2.4.13: Text ur ljudet – en undertext till en film som saknar text, och Ljud C som referens
- **Område:** Synk / GUI
- **Önskemål (ägaren):** en engelsk text till en MKV helt utan SRT, som man sedan kan synka en svensk SRT mot.
- **Ägarens svar:** verktygen fick hämtas till den här datorn (ffmpeg fanns redan, Whisper för NVIDIA och processorn, large-v3-turbo och Silero hämtades med `test/ToolsDl.cs`). Funktionen startas med en knapp när filmen är inläst, och texten ska också kunna väljas som referens.
- **Beslut:**
  - **Länken "Skapa text ur ljudet (film utan text)…"** under listan Referens i ruta 1. Whisper lyssnar ord för ord, `Subtitler.FromWords` gör undertextrader, och texten läggs i ruta 2 som "Text ur filmens ljud (språk)" utan fil. Den visas i listan med taldetekteringen (A) som referens, så rader där inget tal hittades blir röda. Beskedet är "Text skapad ur ljudet" i stället för Bra/Kontrollera/Osäkert. Spara SRT… föreslår `Filmnamn.<språk>.srt`. Ingenting sparas automatiskt.
  - **Ljud C – text ur ljudet** är ett nytt val sist i listan Referens. Den svenska texten synkas mot texten ur ljudet som mot ett textspår, så förslag om radindelning och betydelsejämförelsen fungerar. Inte förvalt.
  - **Radindelningen** (`src/Subtitler.cs`): ny rad efter en paus på 0,9 s, helst vid meningsslut, annars vid komma; högst 2 × 42 tecken och 6 s; två talare får var sin rad med replikstreck när Whisper skriver streck; texten visas 0,2 s före första ordet och står kvar minst 1 s eller 17 tecken per sekund, om nästa rad inte kommer tidigare.
  - **Ingen översättning.** Texten blir på språket som talas.
- **Det mätningen visade, och rättningarna** (Blacklist S04E01, filmens engelska textspår som facit):
  - **Whisper skrev hela filmen med gemener och utan skiljetecken** när den kördes som förut. Whisper får därför en kort inledande text på filmens språk ("Hello. How are you? I am fine, thanks."), efter att språket har avgjorts med `whisper-cli -dl` (4 s). Ord med versal: 440 utan, 810 med.
  - **Orden kom i fel ordning** ("wrong What's with you?"), eftersom SRT-läsaren sorterar efter tid och Whispers ordtider är lika eller går omlott. Ordläget läses nu i filens ordning (`Srt.LoadInOrder`).
  - **Sista ordet före en tystnad fick hela tystnaden som längd** (en rad blev 80 s). Ett ord är nu högst 0,4 s + 0,06 s per bokstav.
  - **Första orden efter en tystnad låg för tidigt.** Ord utanför allt tal flyttas till nästa talavsnitt från taldetekteringen (`SnapToSpeech`), och ett ord som börjar en mening men ligger före en lång paus flyttas till efter pausen (`MoveDangling`).
  - **`-dtw` ändrar inte tiderna** i SRT-utdata. Flaggan är kvar tills vidare.
- **Mätt efter rättningarna:** 453 rader (facit 577). Radstart mot närmaste rad i facit: median 0,24 s, 66 % inom 0,5 s. Ingen rad längre än 2 × 42 tecken, kortaste raden 0,52 s. Den svenska texten synkad mot texten ur ljudet, jämfört med synk mot filmens textspår: median 83 ms, 92 % inom 0,5 s, 18 rader över 1 s. A+B: 182 ms, 96 %, 12 rader. A: 183 ms, 95 %, 11 rader. Whisper tog 64 s på RTX A2000.
- **Provat i fönstret** (samma process, utan klick, hela avsnittet): länken syns, 453 rader skapades, ruta 2 visar "Text ur filmens ljud (engelska)", röda rader där inget tal hittades, språkkoden blev en och Spara SRT… föreslog `…NTb.en.srt`. Synka är släckt så länge texten ur ljudet ligger i ruta 2. Efter byte i listan Referens är ruta 2 tom igen och språkkoden tillbaka på sv. Skärmbild granskad i mörkt läge.
- **Product-check:** oberoende granskning av en subagent (ny funktion). Inget blockerande. Rättat efter granskningen:
  - texten ur ljudet blev kvar i ruta 2 när listan tömdes, och kunde synkas mot en annan film: ruta 2 töms nu tillsammans med listan,
  - Synka var tänd och hade kastat rättningarna i listan: den är släckt medan texten ur ljudet ligger i ruta 2,
  - språkkoden blev kvar på "en" för nästa svenska fil: den gamla koden kommer tillbaka,
  - rader på 1 ms när flera ord flyttades till samma tid: flyttade ord läggs efter varandra (kortaste rad 0,52 s i stället för 0,20 s),
  - ett resultat utan avgjort språk sparas inte i cachen,
  - varningen om lång tid på processorn tittar i rätt cache,
  - "Inte sparad än" byts mot filnamnet efter Spara SRT….
  - **Provat och taget tillbaka:** granskaren misstänkte att ord strax efter ett talavsnitt flyttas fel. En marginal på 0,3 s gav sämre synk (87 % mot 94 % inom 0,5 s) och togs bort.
  - Kan vänta (docs/next.md): programmet frågar inte innan en osparad text försvinner vid byte i listorna, Ljud C använder alltid Whispers orättade text, två namn för samma text ("Spara igenkänd text…" efter Ljud C).
- **Test:** 247 av 247 kontroller (11 nya för text ur ljudet).
- **Ej provat:** klick på länken, Avbryt under arbetet, andra språk än engelska, dator utan NVIDIA-kort, Ljud C i fönstret (bara mätt med `SubDiag`).

## 2026-11-13 – Film utan text: engelsk SRT ur ljudet byggs först, översättningen väntar
- **Område:** Synk / planering
- **Önskemål (ägaren):** "Vad kan du göra för förbättringar för att synka en engelsk text till en mkv helt utan srt som man sen kan synka till en svensk srt eller kanske översätta tal till en svensk srt. Gärna som separata alternativ."
- **Ägarens svar:**
  - **Flytta? ingår** i inställningen Godkänn förslag om radindelning automatiskt (2.4.11), tillsammans med Dela? och Ihop?.
  - **Engelsk SRT ur ljudet byggs först:** Whisper gör en riktig engelsk undertext (rader om högst 2 × 42 tecken, tider efter talet) som sparas bredvid filmen och kan användas som textreferens när en svensk SRT synkas.
  - **Översättningen till svenska hoppas över för nu.** Ingen metod är vald (lokalt eller nättjänst). Önskemål 2 i docs/next.md står kvar.
- **Claudes val:** funktionen byggs i huvudfönstret först. Frågan om Hel säsong förstod ägaren inte, och den gällde mest översättningen.
- **Läget i koden:** Whisper ord för ord med tider (`Audio.GetWords`), taldetekteringen (A) och "Spara igenkänd text…" finns redan. Det som saknas är radindelningen av orden till en undertext, en väg in när bara en film är inläst, och att resultatet används som textreferens.

## 2026-11-13 – 2.4.11: Inställningen Godkänn förslag om radindelning automatiskt
- **Område:** GUI / Hel säsong
- **Önskemål (ägaren):** "Gör en inställning att alltid acceptera föreslå radindelning som referens. Detta ska gälla både enskild fil samt vid hel säsong."
- **Beslut:**
  - **Ny kryssruta i Inställningar**, under Synk: "Godkänn förslag om radindelning automatiskt (när referensen är en text)". Sparas som `autoaccept`, avstängd från början.
  - **Vad som godkänns:** alla förslag som annars visas blå: Dela?, Ihop? och Flytta? (Claudes val: ägaren skrev "radindelning som referens", och Flytta? ger också referensens indelning. Säg till om Flytta? ska hållas utanför.)
  - **Huvudfönstret:** förslagen godkänns en gång direkt efter synken, som ett enda steg. Statusraden säger vad som gjordes. Ctrl+Z ångrar, och då står förslagen kvar som blå förslag. De godkänns inte igen efter varje ändring. Slås inställningen på medan en text visas godkänns förslagen i den direkt.
  - **Rutan ovanför listan** ("Föreslå radindelning som referensen") visas ikryssad och grå med texten "Radindelning som referensen godkänns automatiskt (Inställningar)" så länge inställningen är på. Det egna valet (`propose`) ändras inte och kommer tillbaka när inställningen slås av.
  - **Hel säsong:** förslagen godkänns före sparandet (`LineAligner.AcceptAll`), också förslagen om flytt från betydelsejämförelsen. Vad som gjordes står i tipsrutan för avsnittet och i loggen. Återställ… ångrar.
  - **Koden delas:** `LineAligner.MoveProposals`, `WithMoves`, `Apply` och `CountText` i `Align.cs` används av både huvudfönstret och kön.
- **Provat i fönstret** (samma process, utan tangenttryckningar, Blacklist S04E01 mot filmens engelska textspår, med betydelsejämförelsen): "1 flytt av repliker och 154 delningar gjordes automatiskt", 367 rader blev 522, beskedet Bra både med och utan. Ingen rad kortare än 1 s. 9 rader går fortare än 20 tecken per sekund efter delningarna (ingen före). Ctrl+Z gav tillbaka 367 rader och 155 förslag.
- **Test:** 236 av 236 kontroller (3 nya: alla förslag godkänns på en gång, text utan förslag lämnas orörd, Hel säsong sparar med förslagen godkända och säger det i beskedet).
- **Ej provat:** klick i dialogen Inställningar, fönstret Hel säsong med en riktig säsong, andra filmer. Delningarna är inte genomlästa rad för rad.
- **Product-check:** Claude granskade själv (liten ändring, avstängd från början). Inget blockerande: ändringen går att ångra i båda fönstren (Ctrl+Z, Återställ…), och statusraden, tipsrutan och loggen säger vad som gjordes. Fråga till ägaren: ska Flytta? ingå? Kan vänta (docs/next.md): antalet ändringar syns inte i listan i Hel säsong, snabba rader efter delning, bara ett avsnitt provat.

## 2026-11-11 – 2.4.10: Betydelsejämförelsen parar repliker: enskilda rader läggs på referensradens tid, och repliker i fel rad blir förslag
- **Område:** Synk / GUI
- **Önskemål (ägaren):** "Kan du testa på hela avsnittet om där blir en förbättring med llama då jag inte kan se någon skillnad", och en skärmbild där "- Han är polis." står sist i en svensk rad medan "He's a cop." står först i nästa engelska rad: "Kan du lösa detta."
- **Mätt på hela avsnittet (Blacklist S04E01) före ändringen:** betydelsejämförelsen flyttade ingenting, eftersom den bara flyttade stycken där minst fyra rader i följd ligger fel. Av 341 säkert parade rader låg 275 inom 0,5 s från sin engelska rad, och 66 låg 0,5–2,7 s ifrån.
- **Ägarens svar:** repliker i fel rad ska lösas som förslag, och enskilda rader ska läggas på den engelska radens tid, med växling.
- **Beslut:**
  - **Repliker paras var för sig.** En rad som börjar med replikstreck börjar en ny replik. Replikerna i texten paras med replikerna i referensen på samma sätt som raderna (ordning, grupper om upp till tre, vektorer från bge-m3). Repliker ned till fem bokstäver jämförs.
  - **Förslaget Flytta?** (blå rader, som Dela? och Ihop?): där replikerna är fördelade på raderna på ett annat sätt än i referensen föreslås referensens indelning, med referensradernas tider. I skärmbildens fall blir två rader tre: "Hans chef kidnappade en nära vän." (03:09,480), "- Han är polis. / - Vem är hans rabbin?" (03:13,484) och "Jag vet inte, men jag har ett namn." (03:16,779). Förslagen visas även när "Föreslå radindelning som referensen" inte är ikryssad, och går före förslag som bara bygger på tider. Rena delningar och sammanslagningar lämnas till Dela? och Ihop?.
  - **Enskilda rader:** en rad vars första replik hör till den första repliken i en referensrad läggs på referensradens starttid, om avvikelsen är 0,15–3 s. Raderna märks ⇄ och ingår i växlingen. Vid flytt framåt följer slutet med så långt det går, vid flytt bakåt står slutet kvar.
  - **Skydd för enskilda rader**, satta efter mätningen (utan dem hamnade rader upp till 2,5 s fel):
    - parningen rad för rad och parningen av repliker måste peka på samma referensrad,
    - referensraden får inte fortsätta en mening från raden före ("...your friend here was assisting him."), och textens rad får inte själv börja mitt i en mening,
    - ingen flytt framåt om en referensrad som ingen replik har parats med börjar under tiden som raden skulle tappa ("Livshotande träff." hör till "Critical hit.", som står före "He couldn't have gone far."),
    - raden går aldrig in i raden före, och blir aldrig kortare än 0,7 s eller 60 % av sin längd,
    - sjunker överlappspoängen mer än 0,01 tas alla enskilda flyttar tillbaka.
  - **Växlingen** sparar nu också radens slut i den andra varianten (`Cue.MeaningAltEnd`).
- **Mätt på hela avsnittet efter ändringen** (`test/PairDiag.cs`): 78 rader läggs på referensradens starttid, och 1 förslag om flytt (skärmbildens). Rader som börjar inom 0,5 s från en referensrad: 83,3 % med den vanliga synken, 89,9 % med betydelsejämförelsen. Beskedet är Bra i båda. De 25 flyttarna på minst 0,5 s är genomlästa rad för rad mot den engelska texten, och ingen såg fel ut.
- **Provat i fönstret** (samma process, utan tangenttryckningar, hela avsnittet): rutan "Betydelse: 78 rader flyttade – bättre", raderna 22 och 23 märkta Flytta? med tre rader "→ blir" under, Godkänn alla förslag (statusraden "Godkände 1 flytt av repliker", raderna 22–24 får engelskans indelning och tider), Ctrl+Z, och växling till vanlig synk. Skärmbild granskad i mörkt läge.
- **Kända begränsningar:**
  - Kursiv och annan formatering försvinner ur rader som ett Flytta?-förslag bygger om.
  - "Planet är klart för start." (1,2 s före "The plane is ready.") flyttas inte, eftersom raden då skulle bli under 60 % av sin längd.
  - Bara repliker med replikstreck delas. Två meningar i samma replik delas inte.
  - Tiden för första körningen med replikerna är inte mätt utan cache (rad för rad tog 19 s).
- **Test:** 233 av 233 kontroller (4 nya: repliker ur rader, förslaget med referensens indelning och tider, en enskild rad som läggs på referensradens start, växling av start och slut).
- **Ej provat:** andra filmer, klick med musen på förslaget, Hel säsong (enskilda rader flyttas där också, men förslagen syns bara i huvudfönstret).
- **Product-check:** Claude granskade själv efter ägarens två svar. Förslagen granskas av användaren innan de används, och de enskilda flyttarna går att växla bort. Kan vänta (docs/next.md): formatering i ombyggda rader, tid utan cache, fler filmer.
- **Nivå:** LIVE

## 2026-11-11 – 2.4.9: Växla mellan den vanliga synken och synken med betydelsejämförelsen
- **Område:** GUI / synk
- **Önskemål (ägaren):** "Kan du visa vanliga synken i programmet men även om det blev en förbättring med llama. Kan du bygga in llama i applikationen."
- **Ägarens svar:** växla och jämför (siffror före och efter, märkta rader, en knapp som växlar). Om att bygga in: "Den är redan inbyggd", alltså ingen ändring. Verktygen laddas fortfarande ner första gången.
- **Beslut:**
  - **Länken ovanför listan** heter "Visa den vanliga synken (utan betydelsejämförelsen)" eller "Visa synken med betydelsejämförelsen". Den syns bara när jämförelsen flyttade något. Det som visas är det som sparas och spelas upp.
  - **Växlingen är en vanlig ändring:** Ctrl+Z ångrar den, och rader som har ändrats för hand rörs inte.
  - **Flyttade rader märks ⇄** i kolumnen #. Tipsrutan visar hur långt raden flyttades och tiden i den andra varianten.
  - **Nytt val i Visa:** "Bara rader som betydelsejämförelsen flyttar (märkta ⇄)".
  - **Rutan Betydelse** säger om det blev bättre: "9 rader flyttade – bättre", "– lika bra" eller "– sämre". Måttet är andelen rader som börjar inom 0,5 s från en referensrad, med den vanliga synken och med jämförelsen. Båda talen står under Detaljer och i tipsrutan.
  - **Beskedet och procenten** ovanför listan räknas på det som visas, så de ändras när man växlar.
- **Teknik:** varje flyttad rad bär sin andra tid (`Cue.MeaningAlt`, `Cue.MeaningOff`), så att växlingen fungerar efter redigering, extra justering och ångra. `Meaning.MarkMoved`, `Switch`, `MovedCount`, `ShowsPlain`, `MeaningReport.Compare`, `MainForm.SwitchMeaning`.
- **Mätt på en text med inlagt fel** (kopior av den svenska texten till Blacklist S04E01 med ett stycke flyttat i filen, synkade från början):
  - +8 s i två minuter (17 rader) och +9 s i två minuter (14 rader): den vanliga synken rättade felet själv, och jämförelsen hade inget att göra.
  - −7 s i tre minuter (31 rader): den vanliga synken lämnade 9 rader 7,3 s fel och gav ändå beskedet Bra. Jämförelsen flyttade de 9 raderna rätt. Kontrollerat rad för rad: "Harold, samla ihop teamet." hamnade på 15:16,000, bredvid "Harold, gather your team." på 15:15,956. Andelen rader i takt gick från 81,4 % till 82,2 %.
- **Test:** 229 av 229 kontroller (5 nya: märkning, växling fram och tillbaka, extra justering, rad ändrad för hand). Provat i fönstret i samma process, utan tangenttryckningar, med filen med −7 s: rutan "Betydelse: 9 rader flyttade", länken, 9 märkta rader, växling (status och ruta byter text), filtret i Visa med tipsrutan, och ångra. Skärmbild granskad i mörkt läge.
- **Ej provat:** klick på själva länken med musen, ljust läge och 200 % skalning, spara efter växling, och Hel säsong (där finns ingen växling, avsnittet sparas med jämförelsen).
- **Product-check:** Claude granskade själv (tillägg till en funktion som är av från början). Rättat: länken stod tätt intill "Sök:". Kan vänta (docs/next.md): F4 hoppar inte mellan flyttade rader, och ett avsnitt i Hel säsong kan inte växlas.
- **Nivå:** LIVE

## 2026-11-11 – 2.4.8: Betydelsejämförelsen parar en rad med två eller tre referensrader, och rättar korta fel
- **Område:** Synk
- **Önskemål (ägaren):** "Bygg det", som svar på förslaget i 2.4.7 om att låta en svensk rad paras med två engelska rader i följd.
- **Beslut:**
  - **Grupper av referensrader:** en rad får paras med en, två eller tre referensrader i följd (`Meaning.MaxGroup = 3`). Varje grupp får en egen vektor för radernas text tillsammans. Avvikelsen mäts mot gruppens första rad. Rader bildar bara en grupp om pausen mellan dem är under 2 s.
  - **Lägre kostnad för byte av nivå:** 1,5 i stället för 2,0 (`Meaning.JumpCost`). En utflykt och tillbaka behöver då minst fyra säkra par i stället för fem.
  - **Ingen kostnad inom 0,1 s från nivån** (`Free`), eftersom översättningar sällan börjar exakt samtidigt som originalet.
  - **Likheten räknas i standardavvikelser** för varje slags grupp för sig, så att rad mot rad och rad mot grupp går att jämföra.
- **Mätt mot Blacklist S04E01** med `test/MeaningDiag.cs` (facit = den vanliga synken, delar flyttade med flit):

  | Fel som lades in | 2.4.7 | 2.4.8 |
  |---|---|---|
  | +3,0 s från 30:00 till slutet (95 rader) | 95 | 95 |
  | +0,7 s i tre minuter (29 rader) | 29 | 29 |
  | −0,3 s i två minuter (17 rader) | 15, och 1 annan rad ändrad | 17 |
  | +1,0 s i en minut (6 rader) | 0 | 6 |
  | +8,0 s i 40 s (5 rader) | 0 | 5 |
  | −1,5 s i 25 s (2 rader) | 0 | 0 |

  Siffrorna är antal rader tillbaka inom 0,3 s. Inga andra rader ändrades i 2.4.8, och den vanliga synken (ingenting förstört) ändras inte.
  - **Bruset:** säkra par inom 0,4 s från sin nivå gick från 180 av 320 till 256 av 341. Med grupper om bara två blev det 250 av 341.
  - **Kostnaden för byte av nivå:** 2,0 missade felen på 5–6 rader. 1,0 rättade dem men flyttade också fyra rader som låg rätt (upp till 0,5 s). 1,5 valdes.
  - **Tid:** 19 s första gången på processorn (16 s med grupper om två), under 0,1 s med cache.
- **Kvar:** fel på färre än tre rader rättas inte, eftersom ett avsnitt behöver tre säkra par. Det är med flit: enstaka par avviker ofta av sig själva.
- **Test:** 224 av 224 kontroller (2 nya: en rad som motsvarar två referensrader paras med båda och ett fel på 7 rader rättas, och bara rader som följer tätt bildar en grupp).
- **Ej provat:** andra filmer och språk, texter där översättningen har fler rader än originalet (då skulle två översatta rader behöva paras med en referensrad, vilket inte är byggt), och allt i fönstret som stod som ej provat i 2.4.7.
- **Product-check:** Claude granskade själv (justering av en funktion som är av från början, mätt före och efter mot samma film, ingen ändring i gränssnittet).
- **Nivå:** LIVE

## 2026-11-11 – 2.4.7: Betydelsejämförelsen provad med riktiga verktyg och mätt mot Blacklist S04E01
- **Område:** Synk / test
- **Önskemål (ägaren):** "Kan du testa åt mig."
- **Provat:** verktygen gick att köra i Claudes miljö den här gången (tidigare anteckningar säger att nedladdade program inte får köras). Allt kördes med programmets egen kod, inifrån PowerShell.
  - **Nedladdningen:** llama.cpp på 2 s och modellen på 13 s, båda godkända mot SHA-256-summorna.
  - **llama-server:** startar med de valda flaggorna på 2,3 s, svarar på `/v1/embeddings` med vektorer på 1024 tal, och stängs efteråt (ingen process kvar).
  - **Modellen:** "Var är han någonstans?" mot "Where is he?" ger likheten 0,96, och "Jag sa att jag skulle bli sen." mot "I told you I would be late." ger 0,91. Meningar som inte hör ihop ger 0,40–0,57.
  - **Tid på processorn:** 20 s för Blacklist S04E01 första gången (577 engelska och 367 svenska rader), 50 ms med cache.
- **Mätt med `test/MeaningDiag.cs`** (svensk SRT mot engelska spåret, facit = den vanliga synken):
  - **Den vanliga synken ändras inte:** 351 av 361 rader parades ihop, 320 säkra par, ingenting flyttat. Beskedet är oförändrat Bra (99,5 % / 83,4 % / 0,92).
  - **Långa fel rättas:** +0,7 s i tre minuter gav 29 av 29 rader tillbaka inom 0,3 s. +3,0 s från 30:00 till slutet gav 95 av 95. Inga andra rader rördes.
  - **Små fel rättas nästan:** −0,3 s i två minuter gav 15 av 17 rader tillbaka, och en rad utanför flyttades 0,3 s (gränsen hamnade en rad fel).
  - **Korta fel rättas inte:** +1,0 s i en minut (6 rader), −1,5 s i 25 s (2 rader) och +8,0 s i 40 s (5 rader) lämnades orörda. Texten har bara cirka 8 rader per minut, och en utflykt och tillbaka kräver minst fem säkra par.
- **Fynd:** bara 180 av de 320 säkra paren ligger inom 0,4 s från sin nivå. Den svenska texten har 367 rader mot 577 engelska, så en svensk rad täcker ofta två engelska och paras då ibland med den andra, vilket ger en avvikelse på en till tre sekunder. Det bruset gör att korta fel inte går att skilja ut.
- **Slutsats:** funktionen är säker att ha påslagen på den här filmen (den ändrar ingenting som är rätt) och rättar fel som varar i minuter. De korta klippen, som var skälet till önskemålet, rättar den inte ännu. Synkmotorns finjustering per replik tar redan dem.
- **Nästa steg (inte byggt):** låta en svensk rad paras med två engelska rader i följd, med en vektor för de två raderna tillsammans. Då mäts avvikelsen mot den första engelska raden, bruset minskar och kortare fel bör gå att hitta. Kostar cirka 10 s till per avsnitt första gången.
- **Ej provat:** frågerutan och nedladdningen i fönstret, Avbryt under jämförelsen, Hel säsong med jämförelsen, andra filmer och andra språk, och en dator där Smart App Control blockerar llama-server.
- **Product-check:** Claude granskade själv (ett mätprogram och dokumentation, ingen ändring i programmet).
- **Nivå:** LIVE

## 2026-11-11 – 2.4.6: Jämför vad raderna betyder (llama.cpp och bge-m3), som en inställning
- **Område:** Synk / verktyg / GUI
- **Önskemål (ägaren):** fler sätt att få så exakt synk som möjligt när svensk text synkas mot engelsk text, och "kan du lägga in llama.cpp som en inställning".
- **Ägarens svar på frågorna:** inställningen ska förbättra själva synken (inte bara kontrollera den), den stora modellen ska användas, rutan ska vara av från början, och funktionen byggs in direkt utan ett mätprogram först. Nya nedladdningar går bra.
- **Beslut:**
  - **Kryssrutan "Jämför också vad raderna betyder"** i Inställningar under Synk, av från början (`meaning` i `settings.txt`). Den gäller huvudfönstret och Hel säsong, och bara när referensen är en text (textspår, SRT eller originaltext), inte ljud.
  - **Efter den vanliga synken** får varje rad en vektor från språkmodellen bge-m3 (över 100 språk). Raderna paras ihop med referensraderna efter betydelse utan att byta ordning. Varje säkert par säger hur långt raden ligger från sin referensrad. Där minst tre par i följd är överens om en avvikelse på minst 0,15 s flyttas raderna dit. En utflykt och tillbaka kräver minst fem par (fyra från 2.4.8). Övriga rader lämnas precis som synkmotorn lade dem.
  - **Enstaka par som avviker räknas inte.** Det skyddar mot rader som svenskan har slagit ihop och som därför paras med fel halva.
  - **Korta rader** (under 8 bokstäver) jämförs inte. De följer med raderna runt omkring.
  - **Gränserna för vad som är ett par** sätts efter spridningen i just de två texterna (2,5 och 4 standardavvikelser), eftersom modellens skala inte är mätt.
  - **Skydd mot fel flytt:** par som ligger mer än 10 s från varandra styr inte tiderna, en flyttad rad får inte överlappa raden före mer än den gjorde innan, och passar texten referensen sämre efter flytten (överlappspoängen sjunker mer än 0,01) tas hela flytten tillbaka.
  - **Går något fel** (verktyget blockerat, modellen startar inte, oväntat svar) lämnas synken som den var, och resultatet säger att jämförelsen inte kunde göras. För få säkra par ger samma sak. Användaren får en kort mening, detaljerna står i loggen.
  - **Avbryt under nedladdningen eller jämförelsen** hoppar över jämförelsen och visar den färdiga synken. I Hel säsong avbryter det kön som vanligt.
  - **Hel säsong:** frågan om nedladdning kommer bara om något avsnitt har en text som referens. Misslyckas jämförelsen för ett avsnitt synkas resten av kön utan den, så att kön inte väntar på modellen för varje avsnitt.
  - **Resultatet** visar en ruta som börjar med "Betydelse:" och hela meningen under Detaljer. I Hel säsong står meningen under listan för avsnittet.
  - **Nedladdningen** frågar första gången vid en synk, med storleken (cirka 440 MB). Svarar man nej synkas texten som vanligt och rutan kryssas ur, så att frågan inte kommer vid varje synk.
- **Verktyg:** llama.cpp b12291 för processorn (25 MB) och `bge-m3-Q4_K_M.gguf` från gpustack på Hugging Face (438 MB), båda MIT-licens, med fasta SHA-256-summor.
  - **llama-server i stället för llama-embedding:** paketet för Windows innehåller inte `llama-embedding.exe` (zip-filen är genomgången). `llama-server.exe` startas dold på en ledig port på 127.0.0.1 med `--embedding --pooling cls`, och programmet frågar den över `/v1/embeddings`. Servern stängs när jämförelsen är klar, och av Windows om Text Sync avslutas oväntat (jobbobjekt).
  - **Bara processorn i första versionen.** Paketet för NVIDIA är 317 MB plus 391 MB CUDA-filer. Det väntar tills tiden på processorn är mätt.
  - **Cache:** vektorerna sparas i `%LOCALAPPDATA%\TextSync\cache` (`.emb`), så en ny synk av samma text går direkt.
- **Teknik:** `src/Meaning.cs` (`Meaning.Apply` och `Refine`, `Embedder`, `LlamaServer`, `Json`), `Tools.LlamaCpu`, `Tools.ModelBgeM3`, `MainForm.EnsureMeaningTools`, `SyncResult.Meaning`, `SeasonOptions.Meaning`.
- **Test:** 223 av 223 kontroller (15 nya), med påhittade vektorer i stället för modellen: rätt synk ändras inte, 20 rader som ligger 1 s fel flyttas rätt och inga andra rörs, enstaka felpar flyttar ingenting, en annan text ändras inte, rader utan vektor följer med, ordningen behålls, ingen ny överlappning, ingen flytt över 10 s, frågan och svaret till servern, cachen, och att synken lämnas orörd utan verktyg. Dialogen Inställningar byggd i samma process. Att en flytt som ger sämre poäng tas tillbaka, och att Avbryt behåller synken, är inte testat (koden är läst).
- **Ej provat:** allt som kräver de riktiga verktygen, eftersom nedladdade program inte får köras i Claudes miljö. Det gäller att llama-server startar med de valda flaggorna, att modellen från gpustack fungerar med den versionen, hur lång tid det tar på processorn, om Smart App Control släpper igenom programmet, och framför allt om jämförelsen gör synken bättre på en riktig film. Nedladdningen i programmet och frågerutan är inte heller provade. Zip-filens kontrollsumma är kontrollerad mot en riktig nedladdning, modellens summa är hämtad från Hugging Face utan att filen laddades ner.
- **Product-check (oberoende granskning):** inget blockerande. Rättat efter granskningen: Avbryt kastade bort den färdiga synken, felmeddelandet kunde innehålla 30 rader engelsk logg från llama-server, ingen kontroll att flytten gjorde synken bättre, ingen gräns för hur långt en rad fick flyttas, flyttade rader kunde överlappa raden före, Hel säsong väntade upp till tre minuter per avsnitt när modellen inte startade och frågade om nedladdning även när alla avsnitt synkas mot ljud, och rutan "för få säkra par" hette fackspråk (nu "Betydelse: inget ändrat"). Kan vänta (docs/next.md): besked om hur lång tid det tar, Smart App Control nämns inte i frågan om nedladdning, raderna före första och efter sista paret följer kantens nivå.
- **Nivå:** LIVE, men av från början och märkt som ny i Inställningar.

## 2026-11-11 – 2.4.5: Knappen Lägg in i MKV… i fönstret Hel säsong
- **Område:** GUI
- **Önskemål (ägaren):** "Jag ser ingen knapp för Lägg till i MKV för en hel säsong. Kan du lägga till denna funktionen." I 2.4.3 fanns funktionen bara som en kryssruta ovanför listan, och den hittade ägaren inte.
- **Beslut:**
  - **Knappen Lägg in i MKV…** (Alt+L) står längst ner i fönstret, mellan Synka alla och Återställ…, som i huvudfönstret: först synka, sedan lägga in. Den gäller alla avsnitt som har en sparad undertext bredvid filmen, också de som står som Redan synkad, och använder SRT-filen som ligger på disken.
  - **En ruta frågar först:** hur många avsnitt det gäller, hur mycket plats kopiorna behöver och hur mycket som är ledigt, och att Återställ… tar bort dem. Knapparna är "Skapa kopiorna" och "Avbryt".
  - **Avsnitt som redan har en kopia hoppas över**, och rutan säger hur många.
  - **Avbryt** fungerar som under synken (samma knapp, två steg). En halvfärdig kopia tas bort.
  - **Beskedet på raden** får tillägget "· MKV skapad" eller "· ingen MKV", med skälet under listan.
  - **Kryssrutan finns kvar**, med ny text: "Lägg in i MKV direkt vid synken (kopia av filmen)". Den är för den som vill ha allt gjort i ett steg.
- **Teknik:** `MuxAll`, `HaveMkvMerge` och `GetRun` i `SeasonDialog.cs`, `SeasonSync.MuxSaved`.
- **Test:** 208 av 208 kontroller (3 nya, med riktig mkvmerge: kopian skapas av den sparade undertexten, skrivs inte över, tas bort av Återställ). Provat i programmet (fönstret i samma process, 200 %, mörkt läge): synk av en påhittad säsong, klick på knappen, frågan, tre kopior skapade, och Återställ… som tog bort kopiorna och undertexterna (6 filer).
- **Ej provat:** riktiga filmer på flera GB, Avbryt medan en kopia skapas, för lite plats, och avsnitt som står som Redan synkad.
- **Product-check:** Claude granskade själv (en knapp till en funktion som redan fanns och var testad).
- **Nivå:** LIVE

## 2026-11-11 – 2.4.4: Tio omgångar räcker för återställning av Hel säsong
- **Område:** filer
- **Fråga:** *De tio senaste omgångarna går att återställa, och äldre tas bort automatiskt. En omgång är en hel säsong (en mapp) med alla sina avsnitt. Räcker tio?* **Svar (ägaren):** "Ja det räcker."
- **Beslut:** ingen ändring i programmet. Gränsen står kvar på tio omgångar (`SeasonUndo.Prune(9)` före en ny omgång i `SeasonDialog.cs`), och omgångar utan något kvar att återställa räknas inte.
- **Nivå:** LIVE

## 2026-11-11 – 2.4.3: Hel säsong – ägarens svar: välja om osäkra sparas, välja ljudmetod, MKV-kopior
- **Område:** GUI / filer
- **Frågor och svar** (frågorna stod i README efter 2.4.2):
  - *Osäkra avsnitt sparas inte. Ska de sparas ändå?* **Svar:** "Låt mig välja."
  - *Film utan textspår synkas mot ljud A, och A+B bara om Whisper redan finns och ett NVIDIA-kort är valt. Rätt?* **Svar:** "Ja men informera användaren och ge alternativ att ladda ner det som behövs."
  - *Räcker det att de tio senaste säsongssynkarna går att återställa?* **Svar:** en motfråga, "Menar du hela säsonger eller episoder?" Hela säsonger. Besvarad i posten ovanför (2.4.4).
  - *Står knappen Hel säsong… på rätt plats?* **Svar:** ja.
  - *Behövs Lägg in i MKV… för en hel säsong?* **Svar:** "Ja det behövs. Både SRT och mkv."
- **Beslut:**
  - **Kryssrutan "Spara även osäkra avsnitt"** ovanför listan, av från början, sparas till nästa gång (`seasonunsure`). Med kryss sparas avsnittet med beskedet "✖ Osäkert – sparad ändå". Kryssar man i rutan efter en kö hamnar de osäkra avsnitten i kön igen.
  - **Fråga före kön när avsnitt saknar textspår** och A+B inte går att använda direkt: rutan säger hur många avsnitt det gäller och har knapparna "Ladda ner och använd A+B" (eller "Använd A+B"), "Använd A" och "Avbryt". Den säger också om A+B blir långsamt utan NVIDIA-kort. Själva nedladdningen frågar som förut, med storleken.
  - **Kryssrutan "Lägg också in undertexten i en kopia av filmen (MKV)"**, av från början (`seasonmkv`). Varje avsnitt får då SRT-filen och `Filmnamn (Text Sync).mkv` bredvid filmen, samma namn och spårinställningar som Lägg in i MKV… i huvudfönstret. Originalfilmen ändras aldrig.
  - **En MKV-kopia som redan finns skrivs aldrig över.** En kopia på flera GB kan inte sparas undan för återställning, så raden säger att den finns och att man tar bort den själv.
  - **Plats:** före kön jämförs filmernas sammanlagda storlek med ledigt utrymme, och varje avsnitt kontrolleras igen. Får kopian inte plats får avsnittet bara SRT-filen, med beskedet Kontrollera.
  - **Återställ… tar bort MKV-kopiorna.** De känns igen på storlek och ändringstid (SHA-256 av en film tar en halv minut). En kopia som har ändrats rörs inte. Bekräftelserutan säger hur många kopior som tas bort.
- **Teknik:** `SeasonOptions.SaveUnsure` och `MakeMkv`, `SeasonSync.Mux` och `MkvCopyPath`, `SeasonUndo.RegisterCreated`, `ConfirmDialog.Choose` (två val och Avbryt).
- **Test:** 205 av 205 kontroller (8 nya), bland annat en riktig MKV-kopia med mkvmerge: skapad med undertexten inlagd, originalet orört, inte överskriven andra gången, borttagen av Återställ. Fönstret provkört i samma process med de nya kryssrutorna (skärmbild, 200 %, mörkt läge).
- **Ej provat:** rutan med de tre knapparna (bara koden är läst), nedladdning efter valet A+B, MKV-kopior av riktiga filmer på flera GB, Avbryt medan en kopia skapas, och varningen om för lite plats.
- **Product-check:** Claude granskade själv (ägarens svar på ställda frågor, båda valen är av från början så att 2.4.2 beter sig som förut).
- **Nivå:** LIVE

## 2026-11-11 – 2.4.2: Hel säsong – synka alla avsnitt i kö, med återställning
- **Område:** GUI / filer
- **Önskemål (ägaren):** "göra så jag kan synka en hel säsong av en serie istället för att behöva göra det avsnitt för avsnitt. Gör så det går att återställa om något inte blir bra." Punkt 5 i `docs/next.md`.
- **Beslut:**
  - **Eget fönster, Hel säsong…** (knapp bredvid Inställningar…, Alt+H). Det öppnas också när man drar in en mapp eller minst två filmer i huvudfönstret. Huvudfönstret är orört i övrigt.
  - **Parning efter avsnittsnummer** i filnamnen (S04E01, 4x01), eller efter att undertexten heter som filmen. Undermappar tas med (tre nivåer, t.ex. `Subs`). Listan visar ett avsnitt per rad och går att rätta: Byt undertext…, Hoppa över.
  - **Vilken undertext som synkas:** den med språkkoden i huvudfönstret, annars en utan språkkod. En text på ett annat språk blir aldrig mål. Den vanliga texten går före text för hörselskadade och tvingad text.
  - **Referens:** filmens engelska textspår (samma val som huvudfönstret). Saknas textspår, eller har det bara tvingad text, används filmens ljud: A, eller A+B om Whisper redan finns och ett NVIDIA-kort är valt. Ljudet kan väljas för alla avsnitt i listan Referens. Verktygen hämtas en gång före kön.
  - **Sparas** som `Filmnamn.sv.srt` bredvid filmen, med samma teckenkodning som Spara SRT…. Metod, bildfrekvensfel, text för hörselskadade och formatering följer huvudfönstret.
  - **Besked per avsnitt:** Bra – sparad, Kontrollera – sparad, Osäkert – inte sparad, Misslyckades. Varningen för fel avsnitt eller olika längd blir Kontrollera i stället för en ruta som stoppar kön. Förklaringen står under listan när raden är markerad.
  - **Osäkra avsnitt sparas inte.** En dålig text bredvid filmen plockas upp automatiskt av spelaren, och det är värre än ingen text.
  - **Avbryt i två steg:** första klicket stannar efter avsnittet som pågår, andra klicket (Avbryt nu) avbryter direkt. Det som är sparat ligger kvar, och Synka resten fortsätter.
  - **Återställ…** byter tillbaka varje undertext mot filen som fanns före och tar bort undertexter som inte fanns före. En bekräftelseruta säger dag, mapp och antal. Återställ avsnittet gör samma sak för en rad.
  - **Återställningen fungerar efter omstart.** Varje omgång (en mapp) har en egen mapp i `%LOCALAPPDATA%\TextSync\undo` med kopior av det som skrevs över och en lista med SHA-256 för det som sparades. De tio senaste omgångarna sparas.
  - **En fil som användaren har ändrat efter synken rörs aldrig** vid återställning (annan SHA-256), och tas aldrig bort. Programmet säger vilka filer det gäller. Filmer rörs aldrig.
  - **Redan synkade avsnitt känns igen** när mappen läggs till igen (samma SHA-256 som i listan): de står som Redan synkad och synkas inte om, och den osynkade filen väljs som undertext i stället för programmets egen.
  - **Öppna i huvudfönstret** läser in avsnittets film och den osynkade undertexten och synkar, så att raderna går att granska och spela upp.
- **Arbetssätt:** ägaren bad om hjälp av subagenter. En byggde parningen och återställningen med tester i ett eget arbetsträd, medan huvudsessionen byggde kön och fönstret. Två granskade sedan oberoende: koden (dataförlust, trådar) och upplevelsen (sju scenarier som en icke-teknisk användare).
- **Rättat efter granskningarna:** redan synkade filer känns igen (förut skulle "Synka alla" ha synkat om allt dagen efter); Språkkod "swe" blir "sv" och sätts tillbaka efter Öppna i huvudfönstret; en omgång per mapp, och Töm listan börjar en ny (förut kunde Återställ… ångra två säsonger under ett namn); en fil som ändrats för hand mellan två synkar får en egen kopia; omgångar utan sparade filer tränger inte undan äldre; text för hörselskadade väljs inte före den vanliga texten; listan kan inte bytas ut medan kön går; dubbelklick på Avbryt blir inte Avbryt nu; frågan om Whisper på processorn kommer före nedladdningen; förklaringen visas under listan och inte bara i tipsrutan; raden säger före synken att en fil skrivs över.
- **Teknik:** `src/Season.cs` (`SeasonPlan`, `SeasonUndo`), `src/SeasonSync.cs` (`ChooseRef`, `SyncOne`), `src/SeasonDialog.cs`. I `MainForm`: `OpenSeason`, `LooksLikeSeason`, `PickTextTrack`, `PrepareGpu`, och `EnsureTools` tar emot vilket fönster som frågar.
- **Test:** 197 av 197 kontroller (67 nya): parning, `Collect`, återställning, och hela kön mot tre påhittade avsnitt med MKV-textspår (förskjutning, fel bildfrekvens, fel text → Osäkert, avbrott, Ta bort formatering, återställning). Provat i programmet (fönstret i samma process, 200 % skalning, mörkt läge, skärmbilder): parad lista, kön, besked, bekräftelserutan, återställt, och samma mapp tillagd igen (Redan synkad).
- **Ej provat:** en riktig säsong (bara testfilmens enda avsnitt finns på datorn), synk mot ljud i kön, nedladdning av verktyg från det här fönstret, riktiga klick och dra-och-släpp av en mapp, Öppna i huvudfönstret, Byt undertext…, Avbryt under en riktig kö, ljust läge, högkontrast, 100–150 % skalning.
- **Product-check:** två oberoende granskningar, inget blockerande kvar. Frågor till ägaren står i README.md under Obesvarade frågor. Kvarstående fynd står i `docs/next.md`.
- **Nivå:** LIVE

## 2026-11-10 – 2.4.1: val av hur SRT-filen sparas, Lägg in i MKV blir Avbryt, versionsnummer i varje commit
- **Område:** GUI / filformat
- **Önskemål (ägaren):** en inställning för hur SRT-filen sparas, så att tecken utanför ASCII (å, ä, ö med flera) visas rätt i olika spelare. Lägg in i MKV… ska bli en avbrytknapp när man trycker på den. Versionsnumret ska öka i varje commit.
- **Frågor och svar:**
  - *Kan man blanda formaten för att öka kompatibiliteten?* Nej, en fil har bara en teckenkodning. UTF-8 med BOM är det som fungerar på flest ställen: nya spelare struntar i BOM, och äldre TV-apparater behöver den för att förstå att filen är UTF-8. Programmet sparade redan så, och det är fortfarande förvalt.
  - *Vilka val ska finnas?* **Svar:** tre.
  - *Hur väljs teckentabellen för mycket gamla spelare?* **Svar:** automatiskt efter texten.
  - *Hur ska versionsnumret öka?* **Svar:** ett tredje led per commit (2.4.1, 2.4.2 …). 2.5 sparas till större ändringar som ägaren säger till om.
  - *Behövs fler teckenkodningar i listan i ruta 2?* Nej, inte för nordiska och europeiska texter. Automatisk klarar UTF-8, UTF-16 och gissar mellan västeuropeisk, centraleuropeisk, kyrillisk och grekisk. Det som saknas är hebreiska, arabiska och östasiatiska tabeller, och de läggs till om någon behöver dem.
  - *Upptäck bildfrekvensfel ikryssad som standard?* Den är redan det (`fps` saknas i settings.txt tills man ändrar den, och då gäller ikryssad). Ingen ändring behövdes.
- **Beslut:**
  - **Inställningar → Spara → "SRT-filen sparas för":** De flesta spelare (UTF-8 med BOM, förvalt), UTF-8 utan BOM, eller Mycket gamla spelare (Windows-teckentabell). Sparas i settings.txt (`srtformat` 0, 1 eller 2). Ett annat val än det förvalda står på raden under Metod, så att det inte glöms.
  - **Mycket gamla spelare:** programmet väljer den tabell som saknar minst tecken i texten, i ordningen 1252, 1250, 1251, 1253, 1254, 1257. Tecken som saknas byts mot liknande (… mot ..., typografiska citattecken mot ", tankstreck mot -, ♪ mot #), annars mot ?. Efter Spara SRT… säger statusraden vilken tabell som valdes och hur många tecken som byttes. Texten i programmet ändras inte, bara filen.
  - **Gäller** Spara SRT…, Spara synkad originaltext… och Spara igenkänd text…. **Gäller inte** Lägg in i MKV… (MKV kräver UTF-8) och programmets egna tillfälliga filer.
  - **Lägg in i MKV… är Avbryt** medan MKV-filen skapas, med samma skydd mot dubbelklick som Synka. Synka-knappen är då avstängd. Vid synk och nedladdning är det som förut Synka som är Avbryt.
- **Teknik:** `Srt.Encode`, `Srt.SaveFormat` och `Srt.CodepageName` i `Engine.cs`, `WriteSafely` och `LastSaveNote` i `MainForm.Save.cs`, `busyBtn` i `MainForm.cs`, listan i `SettingsDialog.cs`.
- **Test:** 130 av 130 kontroller (9 nya: BOM och inte BOM, svensk text i 1252, rysk i 1251, polsk i 1250, utbytta tecken, a + ring, och hela vägen via inställningen). Provat i programmet (formuläret i samma process, 200 % skalning): Lägg in i MKV… som Avbryt och Avbryter…, knapparna tillbaka efteråt, och dialogen Inställningar med det nya valet.
- **Ej provat:** en riktig gammal spelare, ett riktigt MKV-arbete som avbryts, och klick i dialogen (valet sattes av testet).
- **Product-check:** Claude granskade själv (en ny inställning med förvalt värde som förut). Kan vänta: statusraden efter Spara synkad originaltext… och Spara igenkänd text… säger inte vilken teckentabell som valdes (det står i loggen).
- **Nivå:** LIVE

## 2026-11-10 – Två oberoende granskningar av ombyggnaden: orsaken till skalningsfelet och rättningar
- **Område:** GUI
- **Bakgrund:** ägaren bad om hjälp av subagenter. En granskade layoutkoden och en granskade ändringen som en icke-teknisk användare. Ingen hittade något blockerande.
- **Orsaken till dubbelskalningen är hittad och rättad.** Skalningen (`AutoScaleDimensions`, `AutoScaleMode`) slogs på överst i konstruktorn. Då skalades varje delträd direkt när det lades till, och en kontroll som fick ny höjd däremellan skalades en gång till. Därför fick rubriken i ruta 1 (lång text, ny höjd) marginalen 24 i stället för 12, men inte ruta 2. Skalningen slås nu på sist i konstruktorn, så att allt skalas exakt en gång. Följd vid 200 %: beskedet under filnamnet i ruta 1, raden med Synka och rutorna längst ner har nu samma luft som vid 100 % (de var för stora förut). Knappen Inställningar… har fått fast bredd, eftersom den med AutoSize blev dubbelt så stor.
- **Rättat efter granskningen av koden:**
  - Avbryt kunde fastna som "Avbryter…" under hela Lägg in i MKV, om man klickade innan mkvmerge hade startat. Processen stoppas nu även då.
  - Högerklick och mittenklick i ruta 1 och 2 öppnade Välj fil. Nu gör bara vänsterklick det.
  - Rutan kunde lysa kvar efter att Välj fil stängdes. Den släcks nu.
- **Rättat efter granskningen av upplevelsen:**
  - En egen siffra visar när text för hörselskadade eller formatering har tagits bort ("Text för hörselskadade borttagen"), med hela beskedet i tipsrutan. Förut stod det bara under Detaljer.
  - "8 avsnitt" heter "Flyttad olika mycket i 8 delar", så att det inte läses som avsnitt av en tv-serie.
  - Procentsiffran har en tipsruta: vad som är normalt, och att de röda raderna bör granskas under 95 %.
  - Hjälpen (`ShowHelp`) nämner Detaljer och Avbryt.
  - "Fält 1/2" heter "ruta 1/2" i felmeddelanden och FAQ.
  - Spara SRT… har Alt+P. Förut delade den Alt+S med Synka.
  - Skärmläsare: Bläddra… och filnamnet säger vilken ruta det gäller och vilken fil som är vald, med hela sökvägen.
- **Test:** 121 av 121 kontroller. Skärmbilder med formuläret i samma process, i 200 % (ägarens maximerade fönster, 3840 × 2259) och i 100 % (1280 × 900): efter synk, Detaljer öppet, knappen som Avbryt.
- **Ej provat:** 125 % och 150 %, högkontrast, riktiga klick och dra-och-släpp, Avbryt under ett riktigt MKV-arbete, och de nya tipsrutorna.
- **Kvar, se `docs/next.md`:** frågor till ägaren (fråga innan osparade ändringar kastas, Detaljer öppet första gången, var Avbryt sitter vid Lägg in i MKV) och mindre fynd.
- **Nivå:** LIVE

## 2026-11-10 – Rättat: ruta 1 och 2 fyllde hela fönstret vid 200 % skalning
- **Område:** GUI
- **Fel (ägaren):** "när man startar programmet så tar val av fil upp hela rutan". På ägarens skärm (3840 × 2400, 200 % skalning, fönstret maximerat) blev ruta 1 och 2 nästan 5 000 bildpunkter höga, så att resten av fönstret hamnade utanför. Felet kom med ombyggnaden samma dag och syntes inte vid 100 % skalning, som skärmbilderna då togs i.
- **Orsak:** rubriken och beskedet i rutorna var etiketter med AutoSize i nästlade tabeller. Vid skalningen mättes de som om de vore några bildpunkter breda, och raderna behöll den höjden. Resultatrutan hade samma fel i mindre skala (tomrum under siffrorna).
- **Beslut:** etiketter som ska bryta text får sin höjd uträknad av programmet efter den bredd de faktiskt har (`FitLabelHeight`), på samma sätt som raderna med knappar och siffror (`FitFlowHeight`). När en höjd ändras görs layouten om strax efteråt (`RelayoutLater`), och en gång när fönstret visas (`RelayoutAll`).
- **Också rättat:** rubriken i ruta 1 fick dubbelt så stor marginal under sig som ruta 2 vid 200 %, så att filnamnen hamnade på olika höjd. Varför marginalen skalades två gånger i just ruta 1 är inte utrett. Luften under rubriken räknas nu ut efter typsnittets höjd i stället.
- **Test:** 121 av 121 kontroller. Provat med formuläret i samma process, nu med samma skalning som det riktiga programmet (`SetProcessDPIAware`) och ägarens sparade fönster (maximerat, 3840 × 2259): tomt fönster, efter synk, Detaljer öppet. Rutorna är lika höga och listan får resten av fönstret.
- **Kvar att veta:** i det minsta fönstret (940 × 600 vid 100 %, alltså hela skärmen på en bärbar dator med 1920 × 1200 och 200 % skalning) syns nästan ingenting av listan efter en synk: rubrik, rutor, resultat, tidslinje och spara-rad tar hela höjden. Det var så även före ombyggnaden. Förslag i `docs/next.md`.
- **Ej provat:** 125 % och 150 % skalning, och att flytta fönstret mellan skärmar med olika skalning.
- **Lärdom för test:** skärmbilder av fönstret ska tas med `SetProcessDPIAware` anropat först, annars körs testet i 100 % oavsett skärm.
- **Product-check:** två oberoende granskningar (layoutkoden och användarens upplevelse) startades samtidigt. Deras fynd står i posten ovanför.
- **Nivå:** LIVE

## 2026-11-10 – Kompakt resultatruta, Synka blir Avbryt, ruta 1 och 2 bredvid varandra
- **Område:** GUI
- **Önskemål (ägaren):** resultatrutan var svårläst och tog plats från listan ("minska ner detta och göra mer plats till själva srt överskådningen"), Synka-knappen ska bli en avbrytknapp när man trycker på den, steg 1 och 2 ska stå bredvid varandra, och man ska kunna klicka var som helst i rutan för att välja fil. En mockup gjordes först och godkändes ("designen såg bra ut. implementera den").
- **Beslut:**
  - **Resultatrutan är två rader i stället för upp till nio.** Rad 1: beskedet (Bra / Kontrollera / Osäkert), en mening, länkarna Föregående/Nästa ställe och knappen **Detaljer**. Rad 2: siffrorna, med samma färger som raderna i listan: procent med referenstext samtidigt (med en liten stapel), röda rader, förslag, rader som bara finns i referensen, rättade rader och förskjutning eller antal avsnitt. I ett smalt fönster hamnar meningen på en egen rad.
  - **Varningar står alltid kvar** under siffrorna (till exempel att MKV-filen är ofullständig). De göms inte under Detaljer.
  - **Detaljer** (Alt+D) fäller ut resten i tre kolumner: hur synken gjordes (metod, förskjutning eller avsnitten), vad färgerna och märkena i listan betyder (bara de som finns just nu) och hur man redigerar i listan. Programmet minns om Detaljer var öppet (`details` i settings.txt). Från början är det stängt.
  - **Synka-knappen är Avbryt medan programmet arbetar** (synk, nedladdning, lägga in i MKV): samma knapp på samma plats, grå med en stoppruta, Alt+A. Efter klicket står det **Avbryter…** och knappen går inte att klicka förrän arbetet har stannat. Den separata Avbryt-knappen är borta.
  - **Skydd mot dubbelklick:** klick på knappen de första 0,7 sekunderna efter starten räknas inte, så att ett dubbelklick på Synka inte avbryter synken direkt.
  - **Ruta 1 och 2 står bredvid varandra** och delar bredden lika. Listorna (Referens, Grafikkort, Ljudspår, Teckenkodning) står under varandra i rutan och fyller dess bredd. Den öppnade listan är så bred som sin längsta rad.
  - **Hela övre delen av rutan väljer fil** (rubrik, filnamn, beskedet under): den lyser upp under muspekaren och öppnar Välj fil vid klick. Bläddra… finns kvar, för tangentbordet. En fil som släpps på en ruta hamnar i just den rutan.
  - **Rutan visar filens namn, inte hela sökvägen.** Sökvägen står i tipsrutan när muspekaren hålls över namnet. Textfältet för sökvägen är borta, så en sökväg kan inte längre skrivas eller klistras in. Dra in filen eller välj den i stället.
- **Rättat på vägen:** raden med Metod och Synka reserverade tomrum under sig (60–95 bildpunkter), eftersom Windows mätte den som om varje del stod på en egen rad. Det är borta, och listan får den platsen också (`FitFlowHeight`).
- **Teknik:** `MakeCard`, `ShowFile`, `MakeChip`, `SetDetails`, `LayoutResult` och `ShowSyncButton` i `MainForm.cs`, `ShowResult` i `MainForm.Sync.cs`. `refBox`, `tgtBox`, `cancelBtn`, `resultLabel` och `audioRow` finns inte längre. Etiketten Grafikkort visas nu framför listan (den skapades förut men lades aldrig in i fönstret).
- **Test:** 121 av 121 kontroller (inga nya, ändringen är bara gränssnitt). Provat i programmet (formuläret kört i samma process, två små SRT-filer, skärmbilder): tomt fönster, efter synk med Bra och med Kontrollera, Detaljer öppet och stängt, knappen som Avbryt och Avbryter…, i 940 × 760, 1280 × 900 och 1500 × 900, mörkt och ljust läge. Listan fick ungefär 105 bildpunkter mer höjd i 1280 × 900 jämfört med första försöket, och mer än så mot den gamla rutan.
- **Ej provat:** riktiga klick och muspekaren över rutorna (bara koden är läst), att släppa en fil på en ruta, Avbryt under en riktig lång synk (lägena sattes direkt), film med textspår, ljudspår och grafikkort i ruta 1, högkontrast och 150 % skalning.
- **Kvar att veta:** i det minsta fönstret (940 × 600) med Detaljer öppet får listan nästan ingen plats. Stäng Detaljer eller gör fönstret större.
- **Product-check:** Claude granskade själv (befintligt innehåll flyttat, inga nya funktioner). Rättat: dubbelklick på Synka avbröt direkt, meningen bröts på fyra rader i ett smalt fönster, tomrum under raden med Synka. Val som Claude gjorde utan svar från ägaren: Detaljer minns sitt läge, och redigeringstipsen står under Detaljer.
- **Nivå:** LIVE

## 2026-11-10 – Fönstrets storlek och plats sparas
- **Område:** GUI
- **Önskemål (ägaren):** "Kom ihåg fönsterstorlek, och om den var maximerad sist."
- **Beslut:** när programmet stängs sparas fönstrets plats, storlek och om det var maximerat (`window` i settings.txt, som `x,y,bredd,höjd,maximerat`). Nästa start öppnas fönstret likadant. Var fönstret maximerat sparas storleken det hade före, så att Återställ ger den tillbaka.
- **Skydd:** fönstret läggs alltid helt inom en skärm som finns. Är den sparade skärmen borta (t.ex. en bortkopplad extern skärm) öppnas fönstret mitt på skärmen där muspekaren är. Det blir aldrig större än skärmen. Första gången, eller om inställningen är trasig, öppnas det som förut (1080 × 1000, mitt på skärmen).
- **Teknik:** `Tools.FormatWindow`, `Tools.ParseWindow` och `Tools.FitWindow`, som används i `MainForm.OnLoad` och `OnFormClosing`.
- **Test:** 121 av 121 kontroller (7 nya). Provat i programmet (formuläret kört i samma process): storleken 1300 × 850 på plats 100,80 kom tillbaka, maximerat kom tillbaka med rätt storlek för Återställ, och en plats utanför skärmen flyttades in. settings.txt återställdes efteråt.
- **Ej provat:** två skärmar på riktigt, och byte av skalning (t.ex. 100 % → 150 %) mellan två starter. Storleken sparas i bildpunkter, så fönstret blir då lika stort på skärmen men rymmer mindre.
- **Product-check:** Claude granskade själv (liten ändring). Rättat: en plats utanför alla skärmar hamnade i skärmens hörn, nu mitt på skärmen.
- **Nivå:** LIVE

## 2026-11-10 – .gitattributes för enhetliga radslut
- **Område:** projektstruktur
- **Fråga (från README, "Obesvarade frågor"):** ska en `.gitattributes` läggas till för enhetliga radslut? **Svar (ägaren):** ja ("skapa en sån fil").
- **Beslut:** `.gitattributes` i projektets rot. Textfiler (`.cs`, `.ps1`, `.md`, `LICENSE`, `.gitignore`) lagras med LF i git och har Windows-radslut (CRLF) i arbetsmappen, oavsett hur git är inställt på datorn. `.ico`, `.exe` och `.png` är binära och rörs aldrig.
- **Varför:** `src/Mkv.cs` hade blandade radslut, git varnade vid varje commit, och en ändring på en rad kunde visas som att hela filen var ändrad.
- **Följd:** inget i programmet ändras. I git låg alla filer redan med LF, så commiten innehåller bara den nya filen och dokumentationen. Arbetsmappens filer hämtades ut på nytt efter commiten, så att alla har CRLF.
- **Test:** 114 av 114 kontroller efter att `src/Mkv.cs` fått enhetliga radslut.
- **Nivå:** LIVE

## 2026-11-10 – Inställningar i en egen ruta
- **Område:** GUI
- **Fråga (från README, "Obesvarade frågor"):** ska inställningarna flyttas till en egen ruta? Raden under fält 2 hade tre kryssrutor och bröts på två rader. **Svar (ägaren):** ja ("implementera alla dina förslag").
- **Beslut:**
  - Knappen **Inställningar…** längst upp till höger (Alt+I) öppnar en ruta med **Utseende**, **Upptäck bildfrekvensfel**, **Ta bort text för hörselskadade** och **Ta bort kursiv och annan formatering**, var och en med en rad förklaring. **OK** sparar och gäller direkt, **Avbryt** ändrar ingenting.
  - **Metod** och **Synka** står kvar i huvudfönstret, eftersom de hör till varje synk.
  - **Under Metod står vilka inställningar som avviker från det vanliga**, till exempel "Inställningar: text för hörselskadade tas bort · bildfrekvensfel upptäcks inte". Raden syns inte när allt är som vanligt. Så glöms en inställning inte bort i rutan.
  - **Allt fungerar som förut** när ett val ändras: text för hörselskadade rensas direkt efter en synk och går att ångra med Ctrl+Z, och formateringen tas bort eller kommer tillbaka direkt.
  - **"Upptäck bildfrekvensfel" sparas nu** till nästa gång (`fps` i settings.txt). Förut var den alltid ikryssad vid start.
  - **Beskedet under fält 2 är kortare** ("Rättat: kodade tecken på 14 rader, formatering på 3 rader. 2 rader utan text borttagna.") och bryts på två rader i ett smalt fönster. Det längre beskedet hamnade under Teckenkodning.
- **Teknik:** kryssrutorna `fpsCheck`, `hiCheck` och `plainCheck` finns kvar i `MainForm` som bärare av valen och deras händelser, men visas inte. `SettingsDialog` läser och sätter dem.
- **Test:** 114 av 114 kontroller. Provat i programmet: rutan öppnad, formatering ikryssad och bildfrekvensfel urkryssad, OK gav direkt "Formatering borttagen på 74 rader", raden under Metod och rätt värden i settings.txt. Öppnad igen visade rutan de sparade valen, och Avbryt ändrade ingenting. Skärmbilder i mörkt läge.
- **Ej provat:** ljust läge och högkontrast (där Utseende inte visas), byte av utseende från rutan, och 150 % skalning.
- **Product-check:** Claude granskade själv (befintliga val flyttade, inga nya). Rättat under arbetet: beskedet under fält 2 krockade med Teckenkodning. Kan vänta: "Föreslå radindelning som referensen" och Visa står kvar ovanför listan, eftersom de hör till listan.
- **Nivå:** LIVE

## 2026-11-10 – Koder från ASS, MicroDVD och webbsidor
- **Område:** text
- **Önskemål (ägaren):** "implementera alla dina förslag", efter listan över taggar och koder som programmet inte rörde (se "Kända gränser" i posten nedan, som den här posten ersätter).
- **Beslut:** alltid vid inläsningen, på samma sätt som övrig lagning (raden märks ✎ och räknas som "trasig formatering"):
  - **`\N`** (radbrytning i ASS) blir en riktig radbrytning.
  - **`{\i1}…{\i0}`, `{\b1}`, `{\u1}`, `{\s1}`** (ASS) görs om till `<i>`, `<b>`, `<u>`, `<s>`. Andra koder i samma klammer står kvar (`{\an8\i1}` → `{\an8}<i>`). Det som inte stängs stängs sist i raden.
  - **`<p>` och `<div>`** tas bort, och där de slutar blir det en ny rad. **`<span>`, `<sup>`, `<sub>`, `<small>`** och **länkar (`<a href=…>`)** tas bort, och texten står kvar.
  - Taggarna från webbsidor räknas bara med små bokstäver, och attribut måste se ut som `namn=värde`. "Kör in på \<P\>", "\<small talk\>" och ett ensamt `<a>` är vanlig text.
- **Med rutan "Ta bort kursiv och annan formatering":** koder från MicroDVD tas också bort (`{y:i}`, `{c:$0000ff}`, `{f:…}`, `{s:…}`, `{P:…}`, högst 40 tecken). Utan rutan står de kvar.
- **Kända gränser:** `\h` (hårt blanksteg i ASS) rörs inte. `<span style="font-style:italic">` blir vanlig text och inte kursiv. Reklamtexten i en länk står kvar (bara taggen tas bort).
- **Test:** 114 av 114 kontroller (4 nya). Inte provat i programmet mot en riktig fil med sådana koder.
- **Product-check:** Claude granskade själv (tillägg till lagningen i posten nedan, samma regler om vanlig text inom vinkelparenteser och om mönster som inte får bli långsamma). Inget blockerande.
- **Nivå:** LIVE

## 2026-11-10 – 2.4: rader utan text tas bort, rättade rader märks, \<br\> blir radbrytning
- **Område:** text / GUI
- **Önskemål (ägaren, svar på det som stod kvar efter posten nedan):** ta bort rader som bara bestod av formatering. Markera vilka rader som har rättats. `<br>` brukar betyda ny rad. Version 2.4.
- **Beslut:**
  - **Rader utan text tas bort.** Blir ingen text kvar när en rad rättas vid inläsningen (den bestod bara av formatering, `&nbsp;` eller `<br>`) tas raden bort, och raden under fält 2 säger hur många ("3 rader utan text borttagna."). En rad som blir tom senare, till exempel `{\an8}` ensam med rutan "Ta bort kursiv och annan formatering" ikryssad, sparas inte (`Srt.ToSrt` hoppar över rader utan text). Det gäller alla filer som programmet sparar.
  - **Rättade rader märks med ✎** i kolumnen # i listan. Verktygstipset på raden visar vad som stod i filen. Resultatrutan säger hur många rader som rättades, och **Visa → Bara rättade rader** visar bara dem. Märkningen följer raden genom synken (`Cue.Raw`). Den försvinner om radens text ändras för hand eller om raden slås ihop eller delas.
  - **`<br>`, `<br/>` och `<BR />` blir en riktig radbrytning**, alltid vid inläsningen. Ingen spelare tolkar `<br>` i en SRT.
  - **`<strike>` och `<del>`** görs om till `<s>`, på samma sätt som `<em>` och `<strong>`.
  - **Version 2.4.**
- **Claudes tolkning:** "markera" tolkades som en märkning i listan plus ett sätt att se bara de raderna och vad som stod före. Rader som togs bort helt visas inte, eftersom de inte hade någon text.
- **Kända gränser:** `<br>` och `<strike>` räknas i beskedet som "trasig formatering". Andra taggar från webbsidor (`<p>`, `<span>`, `<a>`, `<sup>`) och koder från andra undertextformat (`\N` som radbrytning, `{y:i}` från MicroDVD, `{\i1}` från ASS) rörs inte.
- **Test:** 110 av 110 kontroller (4 nya). Provat i programmet med Blacklist-texten med inlagda fel: 37 rader utan text togs bort vid inläsningen, 148 rader märktes med ✎ och visades ensamma med Bara rättade rader, verktygstipset visade originaltexten, och den sparade filen hade 330 block utan `<br>` eller `<strike>`.
- **Product-check:** Claude granskade själv (mindre tillägg till posten nedan). Inget blockerande.
- **Nivå:** LIVE

## 2026-11-10 – Kodade tecken avkodas alltid, taggar lagas, formatering kan tas bort
- **Område:** text / GUI
- **Önskemål (ägaren):** vissa SRT-filer har `&amp;` och liknande HTML-kodade tecken, och taggar som `<i>` visas som text i en del spelare. Avkoda tecknen alltid. Behåll `<i>` som standard och laga trasiga taggar. Ta bort taggar som ett val, för den som tittar på en TV som visar dem som text. Ta hänsyn till fler taggar än kursiv, till exempel fetstil. Gärna som en inställning.
- **Bakgrund:** SRT har ingen standard och är ren text, så kodade tecken hör aldrig hemma där. De kommer från slarviga konverteringar från webbformat (WebVTT, TTML, HTML). Taggarna `<i>`, `<b>`, `<u>`, `<font>` är en inofficiell del av formatet som de flesta datorspelare tolkar men många TV-apparater inte.
- **Beslut:**
  - **Alltid, vid inläsningen** (texten som ska synkas, en SRT som referens, originaltexten och textspår ur MKV): kodade tecken blir riktiga tecken, och trasiga taggar lagas. Raden under fält 2 säger hur många rader som rättades i texten som ska synkas ("Rättat: kodade tecken (t.ex. &amp;amp;) på 14 rader, trasig formatering (t.ex. \<i\> utan avslut) på 3 rader."). Det går inte att stänga av. Text som skrivs i "Ändra rad" och rader från godkända förslag lagas på samma sätt.
  - **Tecken:** namngivna och numeriska koder som slutar med semikolon (`&amp;`, `&lt;`, `&quot;`, `&#39;`, `&#xE9;`, `&eacute;`, också tecken som emoji). `&nbsp;` blir ett vanligt blanksteg. Dubbelt kodade (`&amp;amp;`) avkodas helt. Okända koder, styrtecken och vanliga &-tecken ("AT&T", "Q&A") står kvar.
  - **Taggar som räknas:** bara rena taggar: `<i>`, `<b>`, `<u>`, `<s>` (utan attribut) och `<font …>` med attribut som `color=`. `<em>` och `<strong>` görs om till `<i>` och `<b>`. Allt annat mellan `<` och `>` är vanlig text: "\<I morgon åker vi.\>", "a < b > c", "I <3 you".
  - **Det som lagas:** stora bokstäver och blanksteg i taggen (`<I>`, `</ i>`); en tagg som inte stängs stängs sist i raden; en som stängs utan att vara öppnad öppnas först i raden (efter `{\an8}`); en stängning för mycket tas bort; fel ordning (`<i><b>x</i></b>`); dubbla och tomma taggar. Rester från WebVTT tas bort när det syns att det är WebVTT: `<c.yellow>…</c>` och `<v Anna>…</v>` (stängningen måste finnas) och tidskoder.
  - **Grundregel:** en text utan kodade tecken och med hela taggar lämnas exakt som den är.
  - **Rutan "Ta bort kursiv och annan formatering (för TV som visar <i> som text)"** står bredvid "Ta bort text för hörselskadade". Inte ikryssad från början, och valet sparas (`striptags` i settings.txt). Den tar bort alla taggarna ovan och koder från ASS-formatet som `{\an8}`.
  - **Rutan ändrar inte den synkade texten i minnet**, utan det som visas i listan, spelas upp och sparas (också "Spara synkad originaltext" och "Lägg in i MKV"). Därför kommer formateringen tillbaka när rutan kryssas ur, utan Ctrl+Z, och rutan fungerar likadant före och efter synken.
- **Claudes tolkning:** "trasiga taggar kan lagas" görs alltid och inte som ett val, eftersom en trasig tagg aldrig är avsiktlig. En tagg som stängs utan att vara öppnad tolkas som att formateringen gäller från radens början (vanligt när en rad har delats i två). `{\an8}` behålls när rutan inte är ikryssad, som förut.
- **Kända gränser:** en rad vars text ändras för hand, eller som slås ihop eller delas via ett förslag, medan rutan är ikryssad behåller inte formateringen när rutan kryssas ur (ändras bara tiden behålls den). Okända taggar som `<br>` rörs inte, inte heller av rutan. En rad som bara bestod av formatering blir tom och ligger kvar. Attributen i `<font>` rättas inte (bara taggens namn). En kursiv som börjar i en replik och slutar i nästa lagas replik för replik: den första stängs, och den andra öppnas från början.
- **Test:** 106 av 106 kontroller (18 nya). Provat i programmet med Blacklist-texten med inlagda fel på var tionde rad: 74 rader med kodade tecken och 74 med trasiga taggar rättades vid inläsningen, rutan tog bort formateringen på 185 rader, den sparade filen hade inga taggar eller koder kvar, och formateringen kom tillbaka när rutan kryssades ur. Synken gav beskedet Bra.
- **Ej provat:** en riktig SRT-fil med kodade tecken från en undertextsajt, och en TV som visar taggar som text. "Ändra rad" och godkända förslag med rutan ikryssad är inte provade i programmet.
- **Product-check (oberoende granskning):** inget blockerande kvar. Rättat: vanlig text inom vinkelparenteser som börjar med I, B, U, S, C eller V togs för taggar och försvann ("\<I morgon åker vi.\>", "a < b > c"); ett `<` följt av många blanksteg hängde programmet i 20 sekunder; delade rader och egna ändringar kunde ge halva taggar; "Ändra rad" med rutan ikryssad tog bort formateringen också när bara tiden ändrades; en stängning för mycket gav dubbla taggar; orimligt djupa taggar blåste upp texten; `&#10;&#10;` gav en tomrad mitt i en replik; emoji som tal och `&AMP;` avkodades inte; "trasiga taggar" i beskedet byttes mot "trasig formatering (t.ex. \<i\> utan avslut)". Kan vänta (docs/next.md): tomma rader, avvisade förslag som kommer tillbaka när rutan ändras, visa vilka rader som rättades. Frågan om en egen ruta för inställningar står i README.md.
- **Nivå:** LIVE

## 2026-11-10 – 2.3: större uppspelning, förslagen visas i listan, sök i texten
- **Område:** GUI
- **Önskemål (ägaren, efter att ha provat 2.2):** play-knappen fungerar, men uppspelningsfönstret ska vara större. Det ska synas tydligare hur det blir med "Föreslå radindelning som referensen". Man ska kunna söka i texten.
- **Beslut:**
  - **Uppspelningen** är tre fjärdedelar av skärmens bredd, minst 960 och högst 1920 bildpunkter (förut alltid 960). På en skärm som är 1920 bred blir det 1440.
  - **Förslagen visas i listan.** Under varje förslag står en eller två kursiva rader märkta **→ blir**, med ljusblå bakgrund, som visar tiderna och texten raden får om förslaget godkänns, och referensraden den då motsvarar. Förut syntes det bara i verktygstipset. Raderna är en förhandsvisning: de sparas inte, räknas inte i "Visar X av Y rader" och kan inte ändras. Högerklick på dem godkänner eller avvisar förslaget, och ▶ spelar stället.
  - **Sök** ovanför listan (Ctrl+F): letar i den synkade texten och i referensen, utan skillnad på stora och små bokstäver, bland raderna som listan visar. Första träffen markeras medan man skriver. Enter = nästa, Skift+Enter = föregående, Esc tömmer. Länkarna Föregående och Nästa gör samma sak. Bredvid står "Träff 2 av 23".
  - **Version 2.3**, eftersom 2.2 var öppen hos ägaren när den nya byggdes.
- **Claudes tolkning:** "visa tydligare hur det ser ut" tolkades som att resultatet av varje förslag ska synas direkt i listan. Sökningen flyttar markeringen till träffen. Den döljer inga rader.
- **Test:** 88 av 88 kontroller (1 ny, för fönstrets bredd). Provat i programmet mot Blacklist: 155 förslag gav raderna "→ blir" (skärmbild i mörkt läge), godkänn från en sådan rad gav 367 → 368 rader, sökning på "kirk" gav 23 träffar med hopp framåt och bakåt, och "xyzzy" gav "Inga träffar.".
- **Ej provat:** den större uppspelningen (ägaren provar), och hur lång tid klippet tar att förbereda i den storleken.
- **Product-check:** Claude granskade själv (tre mindre GUI-ändringar). Rättat under arbetet: sökrutan hamnade på en egen rad skild från etiketten, och pilen "↳" såg ut som en fyra i kursiv stil. Kan vänta: F3 hoppar till nästa röda rad och inte till nästa sökträff, och sökningen letar inte i rader som är dolda av valet i Visa (den säger det när inget hittas).
- **Nivå:** LIVE

## 2026-11-10 – Ta bort text för hörselskadade, som en inställning
- **Område:** GUI / text
- **Önskemål (ägaren):** en kryssruta som tar bort text för hörselskadade. Inte ikryssad från början, och valet sparas (`removehi` i settings.txt).
- **Beslut:**
  - Rutan **"Ta bort text för hörselskadade ([MUSIK], (skrattar), talarnamn)"** står bredvid "Upptäck bildfrekvensfel".
  - **Grundregel:** en rad som inte innehåller något av mönstren lämnas exakt som den är, också blanksteg och taggar.
  - **Det som tas bort:** allt inom [hakparenteser], även över flera rader; parenteser som är hela raden, står först på en rad, står sist efter en hel mening eller bara innehåller versaler (minst 6 bokstäver eller flera ord); rader som bara är noter (♪ ♫); talarnamn i versaler först på raden (`JOHN:`, `- MARIA:`, `MAN 2:`, `JOHN (skrattar):`). Rader som blir tomma tas bort, och replikstrecket tas bort när bara en talare blir kvar.
  - **Talarnamn** tas bara bort när samma namn står först på minst två rader i filen. Då är det ett namn och inte en rubrik ("USA: 3, Sverige: 2"). Vanliga ord före kolon (OBS, PS, OK, DAG, ÅR, KAPITEL, DEL m.fl.) tas aldrig bort.
  - **Det som står kvar:** parentes mitt i en mening, också när den börjar på rad två ("Jag träffade Anna / (min syster) i går"); korta förkortningar i parentes ("(WHO)"); versaler utan kolon ("FBI är här", "NEJ!"); klockslag; namn med små bokstäver; rader utan bokstäver ("?!", "…"); sångtexter mellan ♪; positionstaggar som `{\an8}`.
  - **Före synken** rensas texten som ska synkas, eftersom ljudbeskrivningar inte motsvarar tal och kan störa synken mot ljudet. Resultatrutan säger hur många rader som ändrades och togs bort, och att man kryssar ur rutan och synkar igen för att få tillbaka dem. Den rensningen går inte att ångra med Ctrl+Z.
  - **Efter synken** (rutan kryssas i när det finns ett resultat) rensas den synkade texten direkt, som en ändring som går att ångra med Ctrl+Z. Ångrar man kryssas rutan ur, så att rutan och texten stämmer.
  - Skulle färre än 5 rader bli kvar görs ingenting, och programmet säger att nästan allt ser ut som text för hörselskadade.
  - Originalfilen rörs inte förrän man sparar, och då sparas en kopia som vanligt.
- **Kända gränser:** talarnamn med små bokstäver ("John:") och namn som bara förekommer en gång tas inte bort. En text helt i versaler kan förlora början av en mening före ett kolon om samma början återkommer. Originaltexten (separat SRT på filmens språk) rensas inte.
- **Test:** 87 av 87 kontroller (11 nya, en per mönster plus kontroller av att vanlig dialog inte förstörs och att konstig indata inte hänger programmet). Provat i programmet med Blacklist-texten med påhittade `RED:`, `[MUSIK]` och ♪: 43 rader ändrade och 2 borttagna, Ctrl+Z gav tillbaka dem, och synken gav samma besked (Bra) med och utan rutan. **Inte provat mot en riktig text för hörselskadade.**
- **Product-check (oberoende granskning):** inget blockerande. Rättat: orörda rader ändras inte längre (blanksteg vid kursivtaggar försvann), förkortningar och rubriker före kolon står kvar, parentes först på rad två mitt i en mening står kvar, korta förkortningar i parentes står kvar, rader utan bokstäver står kvar, beskrivningar över flera rader och efter kursiv text tas bort, tydligt besked om hur man får tillbaka text som rensades före synken, rutan kryssas ur när rensningen ångras, skydd när nästan allt skulle tas bort, och ett reguljärt uttryck som kunde bli mycket långsamt. Kan vänta (docs/next.md): rensa originaltexten, visa vad som tas bort innan det sker.
- **Nivå:** LIVE
## 2026-11-10 – Spela upp filmen runt en rad (▶ i listan)
- **Område:** GUI
- **Önskemål (ägaren):** en liten play-knapp på varje textrad som spelar 5 sekunder före och 5 sekunder efter, så att man kan kontrollera att texten stämmer med det som sägs.
- **Beslut:**
  - En smal kolumn **▶** längst till vänster i listan, på varje rad (även de grå referensraderna). Klick, tangenten **P** eller högerklick → "Spela upp i filmen" spelar från 5 s före radens start till 5 s efter radens slut.
  - **ffmpeg klipper ut stället** till en liten tillfällig film (960 px bred, med texten inbränd), och **ffplay spelar den** i ett eget fönster som ligger överst och stänger sig själv när klippet är slut. Esc stänger det, också från Text Sync-fönstret. Båda verktygen följer med i ffmpeg-paketet som ljudsynken redan använder (fast URL + SHA-256), så vännerna behöver inte installera något. Saknas de frågar programmet först (cirka 110 MB). VLC och mpv valdes bort eftersom de kräver installation.
  - **Varför två steg:** att låta ffplay hoppa direkt i filmen (`-ss`, `-t`, `-autoexit`) prövades först på papperet. Granskningen visade att ffplay då läser till filens slut innan fönstret stängs (minuter på en film på 14 GB), att starten hamnar på närmaste nyckelbild och att texten kan hamna fel i format där tiderna inte börjar på 0 (.ts). Ett utklippt klipp börjar exakt och på tiden 0. Priset är några sekunders väntan ("Förbereder…" i statusraden).
  - **Texten ovanpå är de synkade raderna som de är just nu**, även osparade ändringar. De skrivs till en tillfällig SRT i `%TEMP%` med tider räknade från klippets början. Verktygen startas i den mappen och får bara filnamn, så att sökvägen inte behöver skrivas om för ffmpegs filter. Klippet och SRT-filen tas bort när uppspelningen är slut, och rester rensas vid nästa start.
  - **Ljudspåret** är det som är valt i listan Ljudspår.
  - **Filmen:** referensfilmen. Är referensen en SRT letar programmet bredvid filerna (samma avsnittsnummer, annars den enda filmen i mappen, annars samma namn som texten). Går det inte att avgöra får man välja filmen, en gång.
  - En ny uppspelning stoppar den förra. Uppspelningen stoppas när en ny fil läses in och när programmet stängs.
- **Teknik:** listan ritar nu alla celler själv (utom i högkontrast, och utom texten på en markerad rad i ljust läge), eftersom Windows annars inte anropar ritningen per cell. Play-knappen är en triangel i länkfärgen. Cellens text är "Spela rad N", så att en skärmläsare säger vad knappen gör.
- **Test:** 76 av 76 kontroller (8 nya: argumenten till ffmpeg och ffplay, vilka rader som följer med och deras tider, val av film). Listan kontrollerades på skärmbilder i ljust och mörkt läge.
- **Ej provat: själva uppspelningen.** ffmpeg och ffplay finns inte på utvecklingsdatorn, och nedladdade program får inte köras i Claudes miljö. Ägaren provar på sin dator: en rad mitt i en stor film, en rad nära början, valt ljudspår 2 och hur lång tid "Förbereder…" tar på en 4K-film.
- **Product-check (oberoende granskning):** ett blockerande fynd (fönstret stängdes inte i tid), löst med de två stegen ovan. Rättat också: klickytan följer med vid rullning (HitTest), skärmläsartext på play-knappen, fokusramen ritas igen, dubbelklick startar inte om uppspelningen, play-knappen ritas rätt på en markerad rad i ljust läge, länken Ångra kommer tillbaka efter nedladdningen, vanlig muspekare medan en synk pågår. Kan vänta (docs/next.md): uppspelningen blir kvar om Text Sync kraschar, ingen uppspelning av filer utan bild.
- **Nivå:** LIVE
## 2026-11-10 – Besked om hur säker synken är, och varning för fel avsnitt
- **Område:** GUI / synk
- **Önskemål (ägaren):** programmet ska säga hur säker synken är och varna för fel avsnitt.
- **Beslut:**
  - **Besked ovanför listan** efter synken: **✔ Bra** (grönt), **⚠ Kontrollera de markerade ställena** (gult) eller **✖ Osäkert** (rött). Beskedet har symbol och text, inte bara färg, och inga siffror. Siffrorna står i detaljerna under och i loggen. Det räknas om efter varje ändring i listan.
  - **Svaga ställen** är avsnitt på 2 minuter där färre än 45 % av raderna börjar inom 0,5 s från en referensrad. Raderna märks **⚠** i kolumnen #, och länkarna **Föregående ställe** och **Nästa ställe** hoppar mellan dem. Finns inga svaga ställen hoppar länkarna mellan de röda raderna.
  - **Varning före synken**, med knapparna **Synka ändå** och **Avbryt** (Avbryt är förvald): när filnamnen har olika avsnittsnummer (S04E01, s4e1, 4x01, "Säsong 4 Avsnitt 1"), eller när texterna slutar mer än 10 minuter och 30 % från varandra. Texter med färre än 50 rader bedöms inte på längd. Mot ljud finns ingen längdkontroll före synken, men beskedet Osäkert säger samma sak efteråt.
- **Gränser (mätta):** Bra kräver att minst 95 % av raderna har referens samtidigt och att minst 65 % börjar inom 0,5 s, utan svaga ställen och utan anmärkningar från motorn. Osäkert är under 45 % och under 90 %, eller motorns poäng under 0,35. Mätt på Blacklist S04E01: rätt text 99,5 % / 83 % / poäng 0,92, samma text baklänges i tiden (beter sig som ett annat avsnitt) 79 % / 35 % / 0,62. Syntetiska tester: rätt 99 % / 93 %, annan film 79 % / 30 %.
- **Mot ljud** (taldetektering) börjar raderna inte lika exakt samtidigt. Där bedöms bara överlappet (svagt ställe = under 60 % av raderna ligger på tal). **Det är inte mätt mot en riktig film**, eftersom ljudverktygen inte får köras i Claudes miljö.
- **Gles referens** (färre än hälften så många rader som texten, t.ex. bara tvingad text): beskedet blir Kontrollera med förklaringen att referensen har för lite text för att bedöma synken.
- **Product-check (oberoende granskning):** inget blockerande. Rättat: synken efter dra-och-släpp startas först när släppet är klart (annars kunde en varningsruta låsa Utforskaren), ingen längdvarning för en ofullständig MKV, egen förklaring för gles referens och för synk mot ljud, förklaring även när beskedet är Kontrollera utan markerade ställen, F4 och Skift+F4 hoppar mellan ställena, högst en varningsruta per synk, filnamnen står i varningsrutan. Kan vänta (docs/next.md): fler skrivsätt för avsnittsnummer, dubbelavsnitt, längdkontroll av originaltexten.
- **Test:** 68 av 68 kontroller (13 nya). Gränssnittet provades inifrån samma process mot Blacklist: rätt text gav Bra, en kopia med S04E02 i namnet gav varningsrutan (Avbryt lämnade allt orört), och texten baklänges gav Osäkert med 9 ställen att hoppa mellan.
- **Kvar:** gränserna bygger på en film och syntetiska data. Ett riktigt fel avsnitt av samma serie har inte provats.
- **Nivå:** LIVE

## 2026-11-10 – MainForm.cs uppdelad i delar
- **Område:** Struktur
- **Beslut (ägaren, se svaren på frågorna samma dag):** `MainForm.cs` (cirka 2 000 rader) är uppdelad i `MainForm.cs`, `MainForm.Load.cs`, `MainForm.Edit.cs`, `MainForm.Audio.cs`, `MainForm.Sync.cs` och `MainForm.Save.cs` (partial class), och tidslinjen ligger i `Timeline.cs`. Ingen kod är ändrad, bara flyttad. `docs/structure.md` visar vad som ligger var.
- **Test:** 55 av 55 kontroller, och gränssnittet startar och läser in testfilmen.
- **Product-check:** Claude granskade själv (ren flytt av kod, inget ändrat för användaren).
- **Nivå:** LIVE

## 2026-11-10 – Svar på de obesvarade frågorna
- **Område:** GUI / ljudsynk / struktur
- **Beslut (ägaren godkände Claudes förslag):**
  - **Smart App Control:** ljudsynken döljs inte. Det svenska felmeddelandet räcker.
  - **Nedladdning:** NVIDIA-användare får ingen extra fråga om ett mindre paket. Den som vill ha det väljer processorn i listan Grafikkort.
  - **Ljud A rekommenderas** när datorn saknar NVIDIA-grafikkort, med en kort förklaring bredvid valet. (Inte byggt än, se docs/next.md.)
  - **Ingen knapp för att ta bort verktygen.** Hjälptexten räcker.
  - **Rättningar från Whisper-kontrollen markeras i listan**, så att man kan granska dem. (Inte byggt än.)
  - **Testutdata översätts till svenska** efter hand, när testfilerna ändras.
  - **`MainForm.cs` delas upp** i delar (partial class), med tidslinjen i en egen fil, innan nästa större funktion.
  - **"Ta bort text för hörselskadade" är inte ikryssad från början.** Valet sparas till nästa gång.
- **Kvar:** frågan om `.gitattributes`. Ägaren svarar senare.
- **Nivå:** LIVE

## 2026-11-09 – Rättningar från product-check: ljudspår, grafikkort, nedladdning, felmeddelanden
- **Område:** GUI / ljudsynk / drift
- **Beslut (ägarens svar):** listan **Ljudspår** visas bara när filmen har mer än ett ljudspår och referensen använder ljudet (Ljud A/B/A+B eller Whisper-kontroll). Engelska väljs först, annars standardspåret, men aldrig ett kommentarspår eller syntolkning om det finns något annat. Valet gäller alla val i listan Referens. För MKV läses spåren ur filen, och för andra format med ffprobe i bakgrunden.
- **Claudes val (övriga punkter från granskningen):**
  - **Nedladdning efter valt grafikkort:** grafikkortet ger CUDA-versionen och turbo, processorn ger processorversionen och small. Finns redan en modell används den. Processorpaketet hämtas inte på NVIDIA när grafikkortet är valt, eftersom CUDA-versionen kan köras med `-ng`. Har CUDA-versionen misslyckats en gång sparas det (`gpuwhisperfailed` i settings.txt), och då hämtas processorpaketet (21 MB) när man väljer processorn. Felmeddelandet säger då hur man gör.
  - **Grafikkort:** nvidia-smi körs en gång i bakgrunden vid start, med högst 5 s. Listan visar "letar…" tills sökningen är klar, och Synka väntar på den. Kort under compute capability 5.0 och drivrutiner före 527 (CUDA 12.4) visas inte. Orsaken skrivs i loggen.
  - **Omstart på processorn:** statusraden säger "Grafikkortet fungerade inte – Whisper börjar om på processorn (tar längre tid)…" innan förloppet går tillbaka.
  - **Taldetekteringen** kan avbrytas.
  - **Whisper-kontrollen** rättar inte längre ensamma rader. Rapporten stämmer därmed alltid med det som ändrades. En ensam avvikande rad är oftast brus i Whispers ordtider.
  - **Diskutrymme** kontrolleras före nedladdningen: 2,5 × zip-filernas storlek + övriga filer + 100 MB. Hjälp-rutan och FAQ säger var verktygen ligger och hur man tar bort dem.
  - **Felmeddelanden** innehåller inte längre ffmpegs och Whispers engelska text. Den skrivs i loggen, och meddelandet hänvisar dit.
  - **Sökvägar till whisper-cli** med tecken utanför Windows teckentabell (t.ex. kyrilliska i användarnamnet) skrivs om till korta 8.3-namn.
- **Test:** 55 av 55 kontroller (9 nya: nvidia-smi-tolkning, förval av ljudspår, att rapporten från Whisper-kontrollen stämmer i 20 scenarier, korta sökvägar, diskutrymme). Kontrollen av Whisper-rapporten misslyckades i 6 av 20 scenarier utan rättningen. Gränssnittet provades inifrån samma process mot Blacklist S04E01 (ett ljudspår, listan dold), och med tre påhittade spår (engelska förvalt, bytet slår igenom på valen). RTX A2000 hittas med den nya kontrollen.
- **Ej provat:** whisper-cli med en sökväg med kyrilliska tecken (nedladdade program får inte köras i Claudes miljö), omstart på processorn och fullt diskutrymme på en riktig dator.
- **Product-check (oberoende granskning):** inget blockerande. Rättat: reserv på processorn när CUDA-versionen inte fungerar (Bör), förklaringen visas före nollan (Bör), ljudspåren i MP4 läses efter att ffmpeg har laddats ner (Bör), kontroll av stängt fönster, nvidia-smis svar i loggen när inga kort hittas och ett eget lås för sökningen. Kan vänta (docs/next.md): ffprobes svar under en synk, turbo efter byte till grafikkort, diskutrymme i `%TEMP%`.
- **Nivå:** LIVE

## 2026-11-09 – 2.1: versionsnummer i filnamnet och mappen Build
- **Område:** Bygge / distribution
- **Önskemål (ägaren):** det ska synas vilken version som ligger på ett USB-minne, och det som byggs ska hamna i en egen mapp.
- **Beslut (ägarens svar på frågorna 9–11):**
  - Programmet heter `TextSync-<version>.exe`, med **bindestreck** (t.ex. `TextSync-2.1.exe`), så att sökvägen inte behöver citattecken i kommandon.
  - Det byggs i **`Build\`**, och testprogrammen i **`Build\test\`**, så att allt som byggs hamnar i samma mapp. `Build/` står i `.gitignore`. Den gamla `TextSync.exe` i roten och `test\bin\` är borttagna.
  - **Äldre versioner ligger kvar** i `Build\`, så att en tidigare version går att dela ut igen.
- **Teknik:** `build.ps1` läser versionen ur `Program.Version` i `src/Program.cs`. Bygget avbryts med ett svenskt felmeddelande om versionen inte hittas, eller om `AssemblyVersion`/`AssemblyFileVersion` inte är samma version med fyra delar (2.1 → 2.1.0.0). Inget i programmet beror på filnamnet: inställningar, verktyg och logg ligger i `%LOCALAPPDATA%\TextSync`, och ikonen hämtas via `Application.ExecutablePath`.
- **Test:** bygget ger `Build\TextSync-2.1.exe` och testprogrammen i `Build\test\`, 46 av 46 kontroller. Med `AssemblyFileVersion` satt till 2.0.0.0 avbröts bygget med meddelandet "AssemblyFileVersion i src\Program.cs ska vara "2.1.0.0" …".
- **Product-check:** Claude granskade själv (liten ändring i bygget). Inga blockerande fynd. Bör: en vän som får en ny version med nytt filnamn kan få två versioner bredvid varandra, och en genväg eller "Öppna med" pekar då på den gamla. Därför står det i docs/operations.md under "Dela ut" att den gamla ska tas bort.
- **Nivå:** LIVE

## 2026-11-09 – Synligt när muspekaren är över rader och knappar
- **Område:** GUI
- **Önskemål (ägaren):** man ska se när man håller muspekaren över saker.
- **Beslut:** raden under muspekaren i listan får en ljus bakgrund (ljust läge 229,241,251, mörkt 52,52,52), och radens egen färg (röd, blå, grå) behålls. De platta knapparna får en tydlig färg när muspekaren är över dem och när de trycks ned, i båda lägena. Listan ritas därför av programmet (OwnerDraw) i båda lägena utom högkontrast, men bara rubrikerna i mörkt läge, den markerade raden i mörkt läge och raden under muspekaren. Allt annat ritas av Windows. Rullistor, kryssrutor, menyer och länkar visade redan detta.
- **Product-check:** Claude granskade själv (liten GUI-ändring). Listraderna kontrollerades på skärmbilder i båda lägena. Knapparnas färg sätts med WinForms `FlatAppearance.MouseOverBackColor` men gick inte att visa på en skärmbild utan riktig mus.
- **Nivå:** LIVE

## 2026-11-09 – Mörkt läge: vita kolumnrubriker och tydlig markerad rad
- **Område:** GUI
- **Problem (ägaren):** kolumnrubrikerna i listan var grå i mörkt läge. Windows mörka tema för rubriker (`DarkMode_ItemsView`) ritar texten grå, och färgen går inte att ändra.
- **Beslut:** i mörkt läge ritar programmet själv rubrikerna (vit text, `ListView.OwnerDraw`). Det gjorde den markerade raden grå på grå, så den ritas också själv, med blå bakgrund (0,95,170) och vit text. Övriga rader, ljust läge och högkontrast ritas av Windows som förut.
- **Product-check:** Claude granskade själv (liten GUI-ändring). Kontrast på den markerade raden cirka 6,5:1.
- **Nivå:** LIVE

## 2026-11-09 – Commit efter varje ändring, product-check före varje commit
- **Område:** Arbetssätt
- **Beslut (ägaren):** Claude committar efter varje ändring, när bygget och testerna går igenom. Product-check körs före varje commit, men inte före push. Bara egna ändringar committas, eftersom en annan session kan arbeta i samma filer samtidigt.
- **Nivå:** LIVE

## 2026-11-09 – 2.0: filter i listan, mörkt läge, förslag om att dela och slå ihop rader
- **Område:** GUI / synk
- **Önskemål (ägaren):** dölja grå rader, visa bara röda rader, mörkt läge, och matcha de svenska raderna mot de engelska (två svenska rader kan slås ihop till en, och en kan delas i två).
- **Beslut (ägarens val i intervjun):**
  - **Visa** ovanför listan: Alla rader, Dölj grå rader, Bara röda rader, Bara förslag. Sparas i `settings.txt` (`view`). Bredvid står "Visar X av Y rader.". I Bara förslag visas också de grå referensrader som ingår i ett förslag.
  - **Utseende** längst upp till höger: Som Windows (förvalt, läser `AppsUseLightTheme` och följer ändringar direkt), Ljust, Mörkt. Sparas (`theme`). Högkontrast går alltid före, och då döljs valet.
  - **Matchning ändrar den sparade filen** men ges som **förslag att granska**: blå rader, verktygstips, högerklick Godkänn/Avvisa, länken "Godkänn alla förslag (N)". Godkänn är ett steg för Ctrl+Z. Avvisade förslag visas inte igen förrän nästa synk.
  - Nya rader får **referensradens tider**, men går aldrig in i grannraderna.
  - Bara **2↔1 och 1↔2**. Sammanslagning som blir längre än **2 rader à 42 tecken** föreslås inte.
  - Delning bara vid **radbrytning eller efter . ? !**, aldrig vid ett godtyckligt mellanslag.
- **Claudes val (efter test på Blacklist S04E01):**
  - Mitt i en mening (radbrytning utan . ? ! före) delas bara om referensens första rad också slutar mitt i en mening ("...", komma eller utan punkt). Utan regeln blev 49 av 164 delningar mitt i en mening, bland annat "…för att få ett / normalt liv…" mot en engelsk rad som slutade med punkt. Med regeln: 155 delningar, och de 38 som delar mitt i en mening följer engelskan.
  - Minsta tidsöverlapp 60 %. 70 % prövades, men de 15 förslag som då försvann var nästan alla riktiga.
  - Inga förslag om referensen har färre än hälften så många textrader som den synkade texten. Mot spåret med bara tvingad text (38 rader) blev förslagen annars fel. Inga förslag mot ljud (A, B, A+B), eftersom "(tal)" och Whisper-fraser inte är en radindelning.
  - Ensamt replikstreck tas bort när en dialograd delas ("- Hem." blir "Hem."). Visar referensen två personer ("- … / - …") får en sammanslagning replikstreck.
- **Teknik:** `Align.cs`, dynamisk programmering över (svensk rad, engelsk rad) med stegen hoppa över, 1↔1, 2↔1 och 1↔2. Poäng = antal rader × tidsöverlapp (gemensam tid / hela spannet). 2↔1 och 1↔2 kostar 0,5. Cirka 10 ms för ett avsnitt (367 × 577 rader). `Theme.cs`: två paletter, färgbyte på alla kontroller (gammal palettfärg → ny), `SetWindowTheme` (DarkMode_Explorer, DarkMode_CFD, DarkMode_ItemsView) och `DwmSetWindowAttribute` 20 för titelraden.
- **Test:** 46 av 46 kontroller (11 nya för matchningen). Gränssnittet provades inifrån samma process mot Blacklist: alla fyra visningslägena, ljust → mörkt → ljust, Godkänn alla (367 → 522 rader) och Ctrl+Z (367), dialogrutan i mörkt läge.
- **Kvar:** meddelanderutor (MessageBox), kryssrutans ruta och pilarna i talrutan förblir ljusa i mörkt läge.
- **Product-check (oberoende granskning + ägaren):**
  - Ägaren förstod inte vad en blå rad var. Därför är **förslagen avstängda från början** ("Föreslå radindelning som referensen", sparas som `propose`), och kolumnen **#** visar **Dela?** eller **Ihop?**, så att förslagen inte bara märks med färg.
  - "Godkänn alla" frågar inte först, eftersom Ctrl+Z räcker. Att spara med förslag som inte är godkända frågar inte heller, eftersom förslagen är frivilliga.
  - F3 och "Nej" vid låg matchning byter till Alla rader när den röda raden är dold. Tidigare hände ingenting.
  - En tom lista säger varför den är tom ("Inga röda rader …", "Förslag är avstängda …").
  - Rättat: tiden "Före synk" för andra delen efter en delning, nyckeln för avvisade förslag (nu med radens tid, så att två likadana rader inte avvisas tillsammans) och resultattexten i Bara förslag.
  - Kan vänta (docs/next.md): tabellen för matchningen räknas om helt vid varje uppdatering. Det tar cirka 10 ms för ett avsnitt och uppskattningsvis 100 ms för en långfilm.
- **Nivå:** LIVE

## 2026-11-09 – Bara exe-filen på USB, testerna avgör själva, lokala sökvägar utanför git
- **Område:** Distribution / test / struktur
- **Beslut (product-check före commit):**
  - **Bara `TextSync.exe` delas ut på USB.** Ingen hjälpfil följer med. Ägaren berättar om Windows-varningen vid överlämningen. Snabbstarten står kvar överst i README.md.
  - **`Tests.cs` avgör själv om testerna gick igenom.** Varje kontroll går via `Check(...)`. En misslyckad kontroll skriver `FEL: …`, sista raden är `RESULTAT: …`, och `Tests` returnerar 1 så att `build.ps1 -Test` avslutas med ett fel. Simple bedöms inte i scenarierna med klipp (C, F, G). Första körningen: 35 av 35 kontroller gick igenom.
  - **Sökvägen till testfilmen ligger i `CLAUDE.local.md`**, som står i `.gitignore`. Resten av `CLAUDE.md` checkas in.
- **Varför:** Windows 11 har inget program kopplat till `.md`-filer, så en vän som dubbelklickar på README.md får rutan "Välj en app" och ser sedan rå markdown och utvecklardelen. Testerna returnerade alltid 0, så ett synkfel syntes bara om någon läste cirka 40 rader utdata. Sökvägen innehåller användarnamnet och ska inte följa med om förrådet publiceras.
- **Invändning:** Claude rekommenderade att `build.ps1` skapar en `LÄS MIG.txt` ur snabbstarten, eftersom en vän som möter Windows-varningen annars inte har något skrivet att gå efter. Ägaren valde bara exe-filen.
- **Nivå:** LIVE

## 2026-11-09 – README och LÄS MIG sammanslagna, testbygge i build.ps1, allt på svenska
- **Område:** Struktur / dokumentation
- **Beslut:** LÄS MIG.txt är borttagen. README.md börjar nu med en snabbstart för användare och har sedan ett avsnitt för utvecklare. `build.ps1 -Test` bygger testprogrammen i `test\bin\` och kör `Tests`. Det finns en `CLAUDE.md` med regeln att kommentarer, texter och dokumentation ska vara på svenska. (Först delades README.md ut på USB tillsammans med exe-filen. Det ändrades samma dag, se posten ovan.)
- **Varför:** LÄS MIG.txt hade hunnit bli inaktuell, eftersom hjälpen fanns på tre ställen. Instruktionen för testbygget i operations.md gick inte att bygga med.
- **Nivå:** LIVE

## 2026-11-09 – 1.9: listan visar alla rader i båda texterna
- **Område:** GUI
- **Problem (ägaren):** Listan visade inte alla rader i den engelska texten. Den hade en rad per svensk replik, med bara den engelska rad som överlappade mest bredvid. När en svensk rad täckte två engelska syntes bara den ena, och engelska rader utan svensk rad samtidigt syntes inte alls.
- **Beslut:** Varje engelsk rad som inte redan står bredvid en svensk rad får en egen grå rad i tidsordning, med tomma svenska kolumner. Grå rader sparas aldrig och kan inte tas bort. Dubbelklick eller Enter på en grå rad öppnar "Lägg till rad" med den engelska radens tid. Resultatet visar antalet grå rader. Procenten och de röda raderna räknas som förut, bara på svenska rader. "(tal)"-avsnitt från taldetekteringen (Ljud A) visas inte som grå rader, eftersom de inte är text.
- **Teknik:** Listrader och synkade rader har egna index (`rowCue`/`cueRow`). Redigera, ta bort, F3 och markeringen efter en ändring går via dem.
- **Product-check:** Claude granskade själv (liten GUI-ändring). Det finns inget val för att dölja de grå raderna, eftersom ägaren ville se alla rader. Det kan läggas till om listan blir för lång.
- **Nivå:** LIVE

## 2026-11-09 – 1.8: finjustering per replik + tidskolumner i listan
- **Område:** Synk / GUI
- **Problem (ägaren):** Blacklist S04E01 mot engelska spåret: runt 03:45 kom den svenska texten lite för tidigt. Felsökningen visade två korta klipp som synken missade. Rad 24–40 (03:30–04:33) skulle ha +8,2 s men fick +7,2 s, alltså cirka 1 s för tidigt. Rad 67–71 (07:18–07:38) skulle ha +5,4 s men låg upp till 4,6 s för tidigt och i fel ordning. Mätpunkterna i den styckvisa synken ligger var 10:e s och ser ±30 s, så avsnitt kortare än ungefär en minut suddas ut.
- **Beslut:** Efter den styckvisa synken körs en finjustering per replik (Viterbi över raderna i tidsordning, ±6 s, steg 50 ms). Varje rad får poäng för repliksstart och överlapp mot referensen. Byte av förskjutning kostar lika mycket som en rads hela poäng, så det krävs flera rader i rad som är överens. Små steg är inte tillåtna, eftersom de bara följde slumpvariationer (medianfelet steg från 27 till 72 ms i testerna). Raderna får inte hamna i fel ordning eller överlappa mer än i originalet. Finjusteringen kan slås av med `SyncOptions.RefineCues` för tester.
- **Test:** De syntetiska testerna A–F ger exakt samma resultat som förut. Nytt test G (+1 s i 60 s, ett avsnitt på 20 s före nästa hopp) gav 98,5 % inom 0,3 s före och 100 % efter. På Blacklist hittades klippen 03:30, 04:32, 07:18 och 07:45, och Whispers ordtider bekräftar 07:30. Separat engelsk SRT (OrigSrtDiag, samma facit): utan finjustering 85–94 % inom 0,3 s och 5 rader över 1 s, med finjustering 90–100 % och 0 rader över 1 s. Mot ljud A och A+B blev 90 %-felet 383 → 283 ms och 338 → 272 ms. Antalet rader över 1 s är oförändrat: ljudsynken missar fortfarande klippet vid 07:18. B ensam var redan fel (12 s globalt) och påverkas inte.
- **GUI:** Listan visar nu **Före synk** (tiden i den osynkade filen), **Synkad start/slut** och **Referenstid** (starttiden för referensraden som visas bredvid). Raden får sin tid före synk från synkmotorn (`Cue.OrigStart`) och behåller den när man ändrar den. En tillagd rad visar "— (ny rad)". Kolumnen **Flyttad** visar hur mycket raden flyttades efter omräkningen av bildfrekvensen, alltså samma tal som "Avsnitt" i resultatet. Ett klipp syns som ett hopp i kolumnen. Textkolumnerna fyller bredden, så att listan inte får en vågrät rullist.
- **Product-check:** Ägaren valde kolumnen Flyttad. Att färga rader där synkad start skiljer sig från referenstiden valdes bort, eftersom svenska ofta slår ihop två engelska repliker och det skulle ge falsklarm. Fönstret startar nu 1000 px högt i stället för 800 (begränsat till skärmen), eftersom listan bara visade cirka 3 rader.
- **Nivå:** LIVE

## 2026-11-09 – Varning innan Whisper körs på processorn
- **Område:** GUI
- **Beslut:** Är processorn vald och Whisper-resultatet för filmen inte redan sparat i cachen, frågar programmet innan det startar: det tar ungefär lika lång tid som filmen. Det gäller Ljud B, A+B, Whisper-kontrollen och originaltexten.
- **Varför:** Vänner utan NVIDIA-kort skulle annars vänta 1–2 timmar och bara se en procentsiffra. Ägaren valde varningen i product-check.
- **Nivå:** LIVE

## 2026-11-09 – Product-check av 1.7 (originaltext)
- **Område:** GUI / synk
- **Beslut:** Följande rättades efter en oberoende granskning:
  - Ligger filmen redan i fält 1 och man drar in två SRT-filer, behålls filmen och den andra SRT-filen blir originaltext.
  - Programmet säger till när fler än två SRT-filer dras in, och när originaltexten inte kunde användas.
  - Den sparade originaltexten får språkkod från filnamnet, annars från det språk Whisper hörde, annars en.
  - Steget med originaltexten körs alltid i Smart-läge med bildfrekvensdetektering, oavsett valen för den svenska synken.
  - Väljer man samma fil som i fält 2 får man ett tydligt fel.
  - Info-raden följer valet i listan, och länken byter namn till "Byt …".
  - De rättade raderna sorteras.
- **Ägarens val:** Den synkade engelska texten räknas inte som osparad när fönstret stängs, eftersom cachen gör en ny körning snabb.
- **Nivå:** LIVE

## 2026-11-09 – Separat SRT på originalspråket + Whisper-kontroll
- **Område:** Synk / GUI
- **Beslut:** Har filmen inget eget engelskt textspår kan man lägga till en separat SRT på filmens originalspråk. Det görs med länken "Lägg till undertext på filmens originalspråk (SRT)…", eller genom att dra in filmen och två SRT-filer. Kedjan:
  1. Den engelska SRT-filen synkas grovt mot ljudet, med taldetektering (A) som tider och Whispers fraser som rensning, alltså samma idé som A+B. Det hanterar förskjutning, bildfrekvens och klipp.
  2. Whisper-kontrollen rättar ord för ord det som fortfarande avviker.
  3. Den svenska texten synkas mot den rättade engelska.

  Den rättade engelska texten kan sparas med "Spara synkad originaltext…" (Film.en.srt).
- **Varför:** Ägarens önskemål nr 1 i docs/next.md. Ord för ord-kontrollen söker bara ±60 s, så en SRT med fel bildfrekvens (cirka 5 min drift på 2 timmar) måste först synkas grovt.
- **Test (Blacklist S04E01, engelska spåret förstört med flit, test/OrigSrtDiag.cs):** +7 s, 25→23,976 fps −3 s, klipp vid 20:00 och 10–15 min +3 s gav 88–100 % av de engelska raderna inom 0,3 s. Den svenska texten hamnade inom 0,3 s på 95–100 % av raderna, med 0 rader över 1 s. Direkt svensk synk mot ljudet (A+B) gav 94 % och 8 rader över 1 s. Med bara Whispers fraser som tider blev det sämre: 0,29 s fast avvikelse, och klippfallet blev fel.
- **Kvar:** En fast avvikelse på cirka 0,24 s mot facit, som vid all synk mot ljudet. Ljudet läses ur filmen två gånger (taldetektering och Whisper), men båda resultaten sparas i cachen.
- **Nivå:** LIVE

## 2026-11-09 – Textspår + Whisper-kontroll
- **Område:** Synk
- **Beslut:** Ett eget val i referenslistan, "Spår N + Whisper-kontroll", för varje textspår som inte är tvingat. Whisper körs i ordläge. Varje engelsk rads första ord letas upp i det Whisper hörde (±60 s), och varje träff blir en ankarpunkt. Där minst 6 av de 9 närmaste ankarpunkterna är överens och avviker mer än 1 s från den typiska nivån rättas textspåret innan den svenska texten synkas mot det.
- **Varför:** Ägarens idé. Textspåret kan självt gå ur takt i vissa filmer, och engelska mot engelska går att jämföra ord för ord.
- **Test:** Orört spår gav inga rättningar. Med 10:00–15:00 förskjutet +3 s rättades 42 rader, inga rader utanför ändrades, och svensk synk gick från 40 till 0 rader med mer än 1 s fel.
- **Nivå:** LIVE

## 2026-11-09 – A+B: A ger tiderna, B rensar
- **Område:** Synk
- **Beslut:** I A+B ger taldetekteringen (A) tiderna. Talavsnitt utan några ord från Whisper (musik, effekter) tas bort, och A:s avsnitt får Whispers text i förhandsvisningen. Whisper använder Silero-taldetektering.
- **Varför:** Mätt mot facit på Blacklist S04E01:
  - A: 0,18 s mediafel, 97 % inom 0,5 s.
  - B ensam: 0,47 s mediafel, 50 % inom 0,5 s.
  - Första versionen av A+B, där Whisper gav tiderna: 5,4 s mediafel.
  - Nuvarande A+B: 0,18 s mediafel, 98 % inom 0,5 s, och rätt bildfrekvens.
- **Nivå:** LIVE

## 2026-11-09 – Valbart grafikkort, CUDA 12.4
- **Område:** Verktyg / GUI
- **Beslut:** Grafikkortet för Whisper väljs i referensraden. Där visas NVIDIA-kort, eller processorn. Valet sparas i `settings.txt`. Intel Iris Xe visas inte, eftersom Whisper-versionen bara stöder CUDA (NVIDIA). GPU-paketet bytte från CUDA 11.8 till 12.4, eftersom 11.8 saknade cuBLAS och därför tyst föll tillbaka på processorn. Hela avsnittet tar ungefär 1 minut på RTX A2000, mot 1,5–2 timmar på processorn med turbo-modellen.
- **Varför:** Ägaren ville köra på RTX A2000 och kunna välja kort.
- **Nivå:** LIVE

## 2026-11-09 – Taldetekteringens gräns justerad mot facit
- **Område:** Synk
- **Beslut:** Gränsen börjar på 18 dB över bakgrunden och skärps tills tal täcker högst cirka 50 % av tiden.
- **Varför:** Den första gränsen, 9 dB, hittade tal nästan överallt och gav ungefär 55 s fel.
- **Nivå:** LIVE

## 2026-11-09 – Drift som motsvarar en bildfrekvens byts till exakt bildfrekvens
- **Område:** Synk
- **Beslut:** Om den uppmätta driften motsvarar en känd omräkning, till exempel 4,3 % = 25 → 23,976, används den exakta bildfrekvensen och analysen görs om.
- **Nivå:** LIVE

## 2026-11-08 – Synk mot filmens ljud (A, B, A+B)
- **Område:** Synk / GUI / verktyg
- **Beslut:** Referenslistan har tre val för ljud. Det fungerar för alla filmer, även MP4 och AVI, och kräver ingen textundertext.
  - **A – taldetektering:** ffmpeg läser ut ljudet, bara mittkanalen vid 5.1. Talet hittas via energin i talets frekvensband jämfört med bakgrundsnivån.
  - **B – Whisper:** taligenkänning med whisper.cpp. Den igenkända texten blir referens.
  - **A+B:** se 2026-11-09, där kombinationen ändrades efter mätning.
  - Resultaten sparas i `%LOCALAPPDATA%\TextSync\cache`, så att en ny synk mot samma film går direkt.
  - Whisper-texten kan sparas som en egen undertext med "Spara igenkänd text…".
  - Förval när filmen saknar textundertext: A+B om Whisper redan finns, annars A.
- **Varför:** Ägaren vill kunna synka filmer som saknar undertexter. Hen valde A och B som egna val, och dessutom en kombination.
- **Nivå:** LIVE

## 2026-11-08 – Verktyg laddas ner vid behov, med fasta kontrollsummor
- **Område:** Drift / säkerhet
- **Beslut:** ffmpeg 9.0.2 (Gyan essentials), whisper.cpp b5454 (för processorn, plus CUDA-versionen om det finns ett NVIDIA-kort) och språkmodellen hämtas första gången de behövs. Modellen är large-v3-turbo-q5_0 med NVIDIA-kort och small utan. Programmet frågar först och visar storleken. Varje fil kontrolleras mot en inbyggd SHA-256-summa, och filer som inte stämmer kastas. Allt hamnar i `%LOCALAPPDATA%\TextSync\tools`. ffmpeg som redan är installerat, i PATH eller via winget, används direkt.
- **Varför:** Vännerna får bara exe-filen via USB. Ägaren valde "laddar ner vid behov", och kontrollsummorna skyddar mot manipulerade nedladdningar.
- **Nivå:** LIVE

## 2026-11-08 – Smart App Control stängs inte av
- **Område:** Drift
- **Beslut:** Smart App Control förblir påslaget. Nybyggda versioner testas genom att programmet laddas inifrån PowerShell.
- **Varför:** Ägaren bad om att stänga av det för projektet. Det går inte per mapp eller projekt, utan bara för hela Windows, och det går inte att slå på igen utan ominstallation. Claude ändrar inte säkerhetsinställningar för hela datorn. Ägaren har fått veta var inställningen finns om hen själv vill ändra den.
- **Nivå:** LIVE

## 2026-11-08 – Projektet flyttat
- **Område:** Struktur
- **Beslut:** Projektet ligger i `%USERPROFILE%\Documents\TextSync`.
- **Nivå:** LIVE

## 2026-11-08 – Fler teckenkodningar
- **Område:** Inläsning
- **Beslut:** Text Sync gissar automatiskt mellan UTF-8, västeuropeisk, centraleuropeisk (polska, tjeckiska…) och kyrillisk kodning. Det finns också ett manuellt val, "Teckenkodning", i kort 2. Det återställs till Automatisk när man byter fil.
- **Varför:** Undertexter på polska, ryska, grekiska med flera blev fel tecken.
- **Nivå:** LIVE

## 2026-11-08 – Tillgänglighet: tangentbord och högkontrast
- **Område:** GUI
- **Beslut:**
  - Tidslinjen går att nå med Tab. Pilarna flyttar, PageUp och PageDown flyttar en hel skärm, + och − zoomar och Home går till början.
  - Tidslinjen visar fokus och har en beskrivning för skärmläsare.
  - I Windows högkontrastläge används systemets färger och vanliga knappar.
- **Varför:** Det var kvar som "kan vänta" efter den första granskningen.
- **Nivå:** LIVE

## 2026-11-08 – Kvalitetsmått: andel rader med referenstext, 95 %
- **Område:** GUI / synk
- **Beslut:** Resultatet visas som "Rader med referenstext samtidigt: X av Y (Z %)". Under 95 % frågar Spara och Lägg in i MKV "spara ändå?". Svarar man Nej hoppar listan till första röda raden. F3 går till nästa röda rad.
- **Varför:** Ägaren vill att alla rader ska matcha. Det gamla överlappsmåttet blev 86–92 % även när synken var helt rätt, så en gräns på 95 % hade gett frågan vid varje sparning.
- **Invändning:** Claude föreslog först 75 % på överlappsmåttet. Ägaren ville ha 95 % och att alla rader ska matcha. Det löstes med det nya radmåttet, där en rätt synk ger 98–99,5 %.
- **Nivå:** LIVE

## 2026-11-08 – Rader kan ändras, läggas till och tas bort
- **Område:** GUI / data
- **Beslut:** Dubbelklick eller Enter ändrar text och tid i en dialog, Insert lägger till en rad och Delete tar bort. Allt kan ångras i flera steg med Ctrl+Z eller länken "Ångra", och det finns också i högerklicksmenyn. Ändringarna gäller bara den synkade texten. Originalfilen ändras inte förrän man sparar, och då sparas en säkerhetskopia.
- **Varför:** Ägaren vill kunna ta bort textarnamn, rätta fel och lägga till rader.
- **Invändning:** Claude rekommenderade att bara kunna ta bort, eftersom det ger ett enklare gränssnitt. Ägaren valde full redigering. Därför ligger den i högerklicksmenyn och på kortkommandon, så att huvudvyn inte blir rörigare.
- **Nivå:** LIVE

## 2026-11-08 – Filnamn för VLC/Plex/Kodi
- **Område:** Spara
- **Beslut:** Förvalt namn är `Film.sv.srt`. Det behövs inget val för TV-spelare som kräver `Film.srt`.
- **Varför:** Vännerna tittar med VLC, Plex eller Kodi på dator.
- **Nivå:** LIVE

## 2026-11-08 – Saknat språk på MKV-spår betyder engelska
- **Område:** MKV
- **Beslut:** Har ett spår inget språkelement tolkas det som engelska, enligt Matroska-standarden. Språken visas med svenska namn i spårlistan.
- **Varför:** Spåren visades som "und" medan spelaren visade "English", eftersom mkvmerge utelämnar språket för engelska spår. Det påverkade också vilket spår som valdes automatiskt.
- **Nivå:** LIVE

## 2026-11-08 – Versionsnummer synligt
- **Område:** GUI
- **Beslut:** Versionen visas i fönstrets rubrik, i namnlisten och i alla dialogrutor, till exempel "Text Sync 1.3".
- **Varför:** Vännerna får nya versioner via USB och behöver kunna säga vilken de har när de rapporterar fel.
- **Nivå:** LIVE

## 2026-11-08 – Byggutdata hålls utanför git
- **Område:** Struktur
- **Beslut:** `TextSync.exe` och testprogram byggs med `build.ps1` och checkas inte in (`.gitignore`). Ikonen (`src/TextSync.ico`) checkas in.
- **Varför:** Källkod i git, binärer delas separat via USB.
- **Nivå:** LIVE

## 2026-11-08 – Ingen kodsignering; distribution via USB till vänner
- **Område:** Drift / distribution
- **Beslut:** TextSync.exe är osignerad och delas via USB. Filer från USB får ingen nedladdningsmärkning, så SmartScreen-varningen syns oftast inte.
- **Varför:** Signering kostar pengar (Azure Trusted Signing ≈ 10 USD/mån).
- **Invändning:** Claude rekommenderade signering. Datorer med *Smart App Control* påslaget kan blockera osignerade program helt, och det går inte att klicka sig förbi. Ägaren valde att inte betala. Det står i FAQ:n.
- **Nivå:** LIVE

## 2026-11-08 – MIT-licens
- **Område:** Juridik
- **Beslut:** MIT-licens (`LICENSE`).
- **Nivå:** LIVE

## 2026-11-08 – Användare och nivå
- **Område:** Produkt
- **Beslut:** Ägaren och vänner, icke-tekniska Windows 11-användare. Nivå **LIVE**.
- **Varför:** Programmet ska delas vidare. Ägaren valde först "publiceras öppet" och preciserade sedan till USB till vänner.
- **Nivå:** LIVE

## 2026-11-08 – Gränssnittet på svenska
- **Område:** GUI / språk
- **Beslut:** Bara svenska. Inga språkfiler.
- **Varför:** Användarna är svenska och synkar svenska undertexter.
- **Invändning:** Claude påpekade att en öppen publicering når icke-svensktalande. Det är inte längre aktuellt eftersom programmet delas till vänner.
- **Nivå:** LIVE

## 2026-11-08 – Originalet säkerhetskopieras vid överskrivning
- **Område:** GUI / data
- **Beslut:** Sparar man den synkade texten över originalfilen kopieras originalet först till undermappen `Text Sync original\`, med samma filnamn. En befintlig kopia skrivs aldrig över. Allt sparas via en temporär fil.
- **Varför:** En överskrivning går inte att ångra. Standardnamnet (`Film.sv.srt`) är ofta samma som originalets.
- **Avvikelse:** Ägaren godkände först `namn.original.srt` bredvid filmen. Claude lade kopian i en undermapp i stället, eftersom VLC, Plex och Kodi annars visar `Film.sv.original.srt` som ett extra undertextspår.
- **Nivå:** LIVE

## 2026-11-08 – Inbäddad undertext blir standardspår
- **Område:** GUI / MKV
- **Beslut:** "Lägg in i MKV" sätter den nya undertexten som standardspår. Övriga undertextspår behålls men är inte standard. Originalfilmen ändras aldrig, eftersom en ny fil skapas via `.part` och byter namn när den är klar.
- **Varför:** Texten ska visas direkt när filmen startar.
- **Nivå:** LIVE
