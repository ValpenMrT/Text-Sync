# Text Sync – vanliga frågor

**Windows säger att programmet är blockerat eller farligt.**
Text Sync är inte signerat med ett köpt certifikat.
- Står det *"Windows skyddade datorn"*: klicka **Mer information** och sedan **Kör ändå**.
- Står det att *Smart App Control* blockerade programmet: då går det tyvärr inte att köra på den datorn. Stäng inte av Smart App Control för Text Sync skull, för det går inte att slå på igen utan att installera om Windows.

**Måste jag installera programmet?**
Nej, men då kan det uppdatera sig med ett klick. Första gången du startar filen frågar den:
- **Installera:** programmet läggs i mappen som föreslås (`C:\Program Files\Text Sync`, där Windows har sina program) eller i en mapp du väljer med **Bläddra…**. Det hamnar i Startmenyn och, om du vill, på skrivbordet. Windows frågar om Text Sync får göra ändringar på datorn: svara **Ja**. Det står *Okänd utgivare*, eftersom programmet inte är signerat. Är du inte administratör på datorn behövs en administratörs lösenord. Annars kan du välja en egen mapp, till exempel under Dokument, och då frågar Windows inte. Filen du hämtade kan du sedan ta bort.
- **Kör utan att installera:** programmet fungerar som vanligt och frågar inte igen. Ångrar du dig finns länken **Installera…** längst ner till höger.

**Jag installerade version 2.4.44. Hur flyttar jag programmet till den vanliga programmappen?**
Den versionen hamnade i en dold mapp (`AppData\Local\Programs`). Programmet fungerar och uppdateras där också. Vill du flytta det: stäng Text Sync, hämta den senaste filen från https://github.com/ValpenMrT/Text-Sync/releases, starta den och klicka **Uppdatera**. Visas inte frågan klickar du länken **Installera…** längst ner till höger och sedan **Installera om**. Den gamla filen tas bort och inställningarna följer med.

**Hur tar jag bort programmet?**
Öppna Windows **Inställningar → Appar → Installerade appar**, leta upp Text Sync och välj **Avinstallera**. Svara **Ja** om Windows frågar. Dina filmer och undertexter rörs inte. Kryssa i rutan om du också vill ta bort inställningar och hämtade verktyg. Kopior av undertexter som en äldre version av programmet har skrivit över sparas ändå, och du får veta var de ligger. Använder flera konton på datorn samma installation försvinner programmet för alla. Har du inte installerat programmet räcker det att ta bort filen.

**Hur gör jag?**
1. Dra in filmen (MKV) och den svenska undertexten (SRT, ASS, SSA eller VTT) i fönstret. Det går också att klicka var som helst i ruta 1 eller 2 och välja filen.
2. Klicka **Synka**. Medan programmet arbetar är knappen du klickade på **Avbryt** (också **Lägg in i MKV…**).
3. Titta på några rader i listan. Den engelska texten bredvid ska betyda samma sak, och **Synkad start** ska ligga nära **Referenstid**. **Före synk** visar tiden i din osynkade fil, och **Flyttad** hur mycket raden flyttades. Ett plötsligt hopp i Flyttad betyder ett klipp i filmen. Kontrollera gärna raderna där.
4. Klicka **Spara SRT…**. Filen sparas som `Filmnamn.sv.srt` bredvid filmen, och då hittar VLC, Plex och Kodi den automatiskt. Finns den filen redan föreslås `Filmnamn.synkad.sv.srt`: programmet skriver aldrig över en fil.

**Min undertext är en ASS-, SSA- eller VTT-fil. Går den att använda?**
Ja. Dra in den som en SRT-fil, i ruta 1 eller 2 eller i Hel säsong. Programmet känner igen formatet på innehållet.
- Det som sparas är en SRT, om du inte har valt ett eget utseende (se nästa fråga). Raden under filnamnet i ruta 2 säger det.
- Ur en ASS- eller SSA-fil följer kursiv, fetstil och text överst i bilden med. Typsnitt, färger, exakt placering och ritade figurer följer inte med. Vill du behålla typsnittet, färgen och platsen klickar du på länken **Utseende i filen…** och sedan **Som i filen**. Det ger närmaste motsvarighet till den vanligaste stilen i filen.
- Originalfilen ändras aldrig. Den ligger kvar bredvid den nya SRT-filen, så spelaren kan visa båda tills du tar bort den gamla.
- Andra format, till exempel `.sub` och `.smi`, går inte att läsa in.

**Kan jag ändra typsnitt, storlek, färg eller plats på texten?**
Ja. Klicka på länken **Utseende i filen…** i ruta 2. Överst i fönstret står vilket utseende texten du synkar har, och bilden visar hur det du väljer ser ut.
- **Spelaren bestämmer, sparas som SRT** rekommenderas och är förvalt. Det fungerar överallt. En SRT-fil har oftast inget eget typsnitt: det är spelaren som väljer, och där kan du ändra storlek och typsnitt för alla filmer på en gång.
- **Eget utseende, sparas som ASS** låter dig välja typsnitt, storlek, fetstil, kursiv, färg, kant och plats. Filen heter då `Filmnamn.sv.ass`, eller `Filmnamn.synkad.sv.ass` om `Filmnamn.sv.srt` redan finns. Den fungerar i till exempel VLC, Kodi och mpv, men många TV-apparater visar inte utseendet, eller inte texten alls. Prova en fil på din TV först.
- **Rekommenderat utseende** ställer tillbaka fälten för eget utseende: Arial, vit med svart kant, längst ner i mitten.
- Valet sparas och gäller också filmfönstret, **Lägg in i MKV…** och **Hel säsong**. Filer som redan är sparade ändras inte.
- Kursiva rader och rader som filen själv lägger överst i bilden behåller det. Utseendet gäller hela texten, inte enstaka rader.

**Kan jag synka en hel säsong på en gång?**
Ja. Klicka **Hel säsong…** längst upp till höger, eller dra in mappen med säsongen i Text Sync-fönstret. Det går också att dra in flera filmer och undertexter samtidigt.
1. Programmet parar ihop filmer och undertexter efter avsnittsnumret i filnamnen, till exempel S04E01 eller 4x01. Undertexterna får ligga i en undermapp, till exempel `Subs`. Listan visar ett avsnitt per rad.
2. Kontrollera listan. Markera ett avsnitt och klicka **Byt undertext…** om fel fil är vald eller om undertexten saknas, eller **Hoppa över** om avsnittet inte ska synkas. Med **Originaltext…** väljer du en undertext på filmens språk som hjälp, även om den inte går i takt.
3. Klicka **Synka alla**. Avsnitten synkas ett i taget, och varje undertext sparas som `Filmnamn.sv.srt` bredvid sitt avsnitt. Språkkoden är den som står i huvudfönstret.

Efteråt står ett besked på varje rad:
- **✔ Bra – sparad:** texten går i takt.
- **⚠ Kontrollera – sparad:** synken är inte helt säker. Markera raden för att se varför: förklaringen står under listan. Klicka **Öppna i huvudfönstret** för att granska raderna och spela upp ställen i filmen.
- **✖ Osäkert – inte sparad:** texten verkar inte passa filmen, så ingenting sparades för det avsnittet. Byt undertext och klicka **Synka resten**. Vill du att osäkra avsnitt sparas ändå kryssar du i **Spara även osäkra avsnitt** ovanför listan. Då står det **✖ Osäkert – sparad ändå** på raden, och **Återställ avsnittet** tar bort filen igen.
- **✖ Misslyckades:** något gick fel, till exempel att filen inte gick att läsa. Ingenting sparades för det avsnittet.

Som referens används filmens engelska textspår, eller bildtexten (från Blu-ray eller dvd) om filmen inte har någon vanlig text. Välj **Automatiskt – men bara tiderna i bildbaserad text** i listan Referens om texten i bilderna inte ska läsas. Välj **Automatiskt – med Whisper-kontroll av filmens text** om programmet också ska lyssna på talet och rätta delar av filmens text som inte går i takt. Det tar en till en och en halv minut extra per avsnitt med NVIDIA-grafikkort, och resultatet av kontrollen står under listan när du markerar avsnittet. Också korta fel rättas oftast, ner till två rader. Det som missas är mest ställen där programmet inte hör vad som sägs, till exempel under musik, skottlossning eller när det bara står [ljud] i texten. Där lämnas raderna som de är i stället för att flyttas på en gissning. Går raderna olika mycket fel genom hela filmen rättas inget, och avsnittet får beskedet Kontrollera. Avsnitt utan text synkas då med ljud A+B. Har filmen ingen text alls används en separat text på filmens språk om den ligger bredvid (till exempel `Serie.S01E01.en.srt`), och annars filmens ljud. Programmet frågar då före kön hur du vill göra: **ljud A+B** (säkrast, med taligenkänningen Whisper) eller **ljud A** (snabbt). Saknas verktygen för A+B erbjuder programmet att ladda ner dem, och visar hur stort det är innan något hämtas. Finns Whisper redan och ett NVIDIA-grafikkort är valt används A+B utan fråga. Du kan också välja ljudet för alla avsnitt i listan **Referens** i fönstret.

**Kan undertexten läggas in i själva filmen för en hel säsong?**
Ja, på två sätt. Båda ger en kopia av filmen med undertexten inlagd, `Filmnamn (Text Sync).mkv`, bredvid originalet. SRT-filen sparas alltid också.
- **Efteråt:** klicka **Lägg in i MKV…** längst ner i fönstret Hel säsong när avsnitten är synkade. Alla avsnitt som har en sparad undertext får en kopia, även de som står som Redan synkad. En ruta säger först hur många avsnitt det gäller och hur mycket plats kopiorna behöver.
- **Direkt:** kryssa i **Lägg in i MKV direkt vid synken** ovanför listan innan du klickar Synka alla. Då skapas kopian så fort varje avsnitt är synkat.

- Originalfilmen ändras aldrig. Kopian är lika stor som filmen, så en hel säsong behöver mycket plats. Räcker inte platsen säger programmet det före kön, och de avsnitt som inte får plats får bara SRT-filen.
- Gratisprogrammet MKVToolNix behövs, som för **Lägg in i MKV…** i huvudfönstret.
- Medan kopiorna skapas är **Synka alla** en avbrytknapp, som under synken. Det som redan är klart ligger kvar.
- Finns kopian redan skrivs den inte över. Ta bort den själv om den ska göras om.
- **Återställ…** tar bort kopiorna igen, om de inte har ändrats sedan de skapades. Metod och det du har valt i Inställningar (bildfrekvensfel, text för hörselskadade, formatering) gäller också här.

**Avbryt** stannar när avsnittet som pågår är klart. Det som redan är sparat ligger kvar, och **Synka resten** fortsätter där du slutade. **Avbryt nu** avbryter direkt.

Drar du in samma mapp en annan dag känner programmet igen undertexterna det redan har sparat. De står som **✔ Redan synkad** och synkas inte en gång till, så du kan fortsätta med avsnitten som återstod. Markera ett avsnitt och klicka **Synka igen** om det ändå ska göras om. En undertext som du har ändrat efter synken räknas inte som redan synkad.

Finns det redan en `Filmnamn.sv.srt` bredvid filmen skrivs den inte över. Den synkade texten sparas som `Filmnamn.synkad.sv.srt`, och det står på raden före synken ("Väntar – sparas med nytt namn"). Den gamla filen ligger kvar, så spelaren visar båda texterna tills du tar bort den gamla. Återställ… tar bort den synkade.

Extra justering i huvudfönstret gäller inte här. Finns ingen film för ett avsnitt, men två undertexter på olika språk, används den andra undertexten som referens, och resultatet sparas som `Namn.synkad.srt`.

**Säsongssynken blev inte bra. Kan jag ångra den?**
Ja. Klicka **Hel säsong…** och sedan **Återställ…**. Då tas undertexterna som säsongssynken sparade bort. Filerna som fanns före är orörda, eftersom programmet aldrig skriver över något. Filmerna rörs aldrig. (En säsong som synkades med version 2.4.16 eller äldre får tillbaka filerna som skrevs över då.)
- Det går även efter att programmet har stängts. Rutan som frågar säger vilken dag och vilken mapp det gäller, och hur många filer som byts tillbaka och tas bort.
- Varje mapp du synkar är en egen omgång, alltså en hel säsong med alla sina avsnitt. Återställ… ångrar den senaste. Finns det en äldre omgång kvar säger programmet det efteråt, och då ångrar nästa klick på Återställ… den. De tio senaste omgångarna sparas.
- **Återställ avsnittet** ångrar bara det markerade avsnittet. Den knappen fungerar så länge programmet är öppet. Efter en omstart ångrar du hela omgången med Återställ….
- En undertext som du har ändrat efter synken rörs inte. Programmet säger vilka filer det gäller.

**Vad betyder röda rader och procenten?**
Röda rader har ingen engelsk text samtidigt. Det är ofta helt rätt, till exempel ett utrop eller textarens namn. Procenten visar hur många rader som *har* engelsk text samtidigt, och en lyckad synk brukar ge 98–100 %. Under 95 % frågar programmet innan det sparar. Tryck **F3** för att hoppa till nästa röda rad. Är många rader röda i följd har synken gått fel. Prova då metoden **Avancerad**, eller välj ett annat engelskt spår.

**Vad betyder grå rader?**
Listan visar alla rader i både den svenska och den engelska texten. En grå rad är en engelsk rad som inte står bredvid någon svensk rad, till exempel när en svensk rad täcker två engelska. Grå rader sparas aldrig. Dubbelklicka på en grå rad om du vill lägga till en svensk rad på samma tid.

**Kan jag dölja de grå raderna, eller bara se de röda?**
Ja, välj i **Visa** ovanför listan: **Alla rader**, **Dölj grå rader**, **Bara röda rader**, **Bara förslag**, **Bara grå rader** eller **Bara rader att kontrollera** (märkta ⚠). Du kan också klicka på en färgad ruta i resultatet, till exempel **2 röda rader**, **⚠ 14 rader att kontrollera**, **155 förslag** eller **215 bara i referensen**. Då visar listan bara de raderna, och ett klick till på samma ruta visar alla rader igen. Det gör också knappen **Visa alla rader**, som syns bredvid Visa så länge några rader är dolda. Bredvid Visa står hur många rader som visas, eller varför listan är tom. Valet sparas till nästa gång. Det påverkar bara listan, inte filen du sparar. Trycker du **F3** när de röda raderna är dolda, byter listan till **Alla rader**.

**Kan programmet dela eller slå ihop svenska rader så att de blir som de engelska?**
Ja. Kryssa i **Föreslå radindelning som referensen** ovanför listan. Rutan är avstängd från början, och valet sparas till nästa gång. Programmet föreslår då ändringar, men ändrar ingenting förrän du godkänner. Förslagsraderna har blå text, och i kolumnen **#** står **Dela?** eller **Ihop?**:
- **Dela:** en svensk rad som täcker två engelska rader delas i två, till exempel "- Vart då? / - Hem." blir "Vart då?" och "Hem.".
- **Slå ihop:** två svenska rader som tillsammans motsvarar en engelsk rad blir en.

De nya raderna får den engelska radens tider. Direkt under varje förslag står hur raden blir om du godkänner det: en eller två kursiva rader märkta **→ blir**, med de nya tiderna och texten. De raderna är bara en förhandsvisning och sparas inte. Högerklicka (eller tryck **Skift+F10**) för att **godkänna** eller **avvisa** det, eller klicka **Godkänn alla förslag** ovanför listan. Förslag som du inte godkänner påverkar inte filen du sparar. **Ctrl+Z** ångrar, även om du godkände alla på en gång.

**Kan programmet godkänna förslagen åt mig?**
Ja. Kryssa i **Godkänn förslag om radindelning automatiskt** i **Inställningar**. Då delas rader, slås ihop och får repliker flyttade (Dela?, Ihop? och Flytta?) direkt efter synken, utan att du godkänner varje förslag. Det gäller både en enskild fil och **Hel säsong**, när referensen är en text (inte ljud).
- **I huvudfönstret** står det i statusraden hur många ändringar som gjordes. **Ctrl+Z** ångrar alla på en gång, och då står de kvar som blå förslag som du kan godkänna ett i taget.
- **I Hel säsong** sparas avsnittet med ändringarna. Hur många som gjordes står i tipsrutan för avsnittet. **Återställ…** ångrar.
- Rutan **Föreslå radindelning som referensen** ovanför listan är ikryssad och grå så länge inställningen är på.

Antalet rader kan ändras mycket. I ett provat avsnitt blev 367 svenska rader 522, eftersom de engelska raderna var kortare. Delningar och sammanslagningar jämför bara tider och längd, så en delning kan ibland hamna fel. Titta därför på några rader efteråt.

Programmet föreslår bara det som går att göra säkert:
- En rad delas bara vid en radbrytning eller efter . ? !. Mitt i en mening delas den bara om den engelska raden också slutar mitt i en mening.
- Två rader slås inte ihop om texten då blir längre än två rader à 42 tecken.
- Förslag görs bara mot engelsk text (textspår eller SRT), inte mot ljudet, och inte mot ett spår med bara tvingad text.

Det är vanligt med många delningar men få sammanslagningar, eftersom svensk text ofta slår ihop två engelska repliker.

**Kan programmet vara mörkt?**
Ja. Klicka **Inställningar…** längst upp till höger och välj **Utseende**: **Som Windows** (förvalt), **Ljust** eller **Mörkt**. Som Windows följer inställningen *Välj appläge* under Inställningar → Anpassning → Färger och byter direkt när du ändrar den. Meddelanderutor (till exempel Hjälp) är alltid ljusa, eftersom Windows ritar dem. Med högkontrast i Windows används alltid Windows färger.

**Hur vet jag om synken blev bra?**
Efter synken står ett besked ovanför listan:
- **✔ Bra:** texten går i takt med referensen.
- **⚠ Kontrollera de markerade ställena:** på några ställen passar texten sämre. Raderna där är märkta ⚠ i listan. Klicka **Nästa ställe** och **Föregående ställe** för att hoppa mellan dem, eller tryck F4 och Skift+F4.
- **✖ Osäkert:** texten verkar inte passa. Den kan höra till ett annat avsnitt eller en annan version av filmen.

Under beskedet står siffrorna på en rad, med samma färger som raderna i listan: hur många procent av raderna som har referenstext samtidigt, antal röda rader, förslag, rader som bara finns i referensen och rader som rättades vid inläsningen. Varningar står alltid kvar under siffrorna.

**Var står förskjutningen, och vad färgerna betyder?**
Klicka **Detaljer** till höger om beskedet. Där står hur synken gjordes (metod, förskjutning eller avsnitt), vad färgerna och märkena i listan betyder och hur du redigerar i listan. **Dölj detaljer** fäller ihop rutan igen, så att listan får mer plats. Programmet kommer ihåg om du hade Detaljer öppet.

**Å, ä och ö blir fel i min spelare. Vad gör jag?**
Klicka **Inställningar…** och välj under **Spara** vad SRT-filen sparas för:
- **De flesta spelare** (förvalt): UTF-8 med BOM. Fungerar i Plex, Jellyfin, VLC, Kodi och de flesta TV-apparater. Prova alltid det först.
- **UTF-8 utan BOM:** om första raden börjar med skräptecken i ett program.
- **Mycket gamla spelare:** för en gammal dvd-spelare eller TV som inte kan UTF-8. Filen sparas då i den Windows-teckentabell som passar textens språk: västeuropeisk för svenska och engelska, kyrillisk för ryska och så vidare. Tecken som inte finns i tabellen byts mot liknande, till exempel ♪ mot #, och programmet säger hur många.

Spara sedan filen igen med **Spara SRT…**. Valen går inte att blanda, eftersom en fil bara kan ha en teckenkodning. Det första valet är det som fungerar på flest ställen: nya spelare struntar i BOM, och äldre TV-apparater behöver den. **Lägg in i MKV…** påverkas inte, där är texten alltid UTF-8.

**Hur ser jag att en text är synkad med Text Sync, och med vilken version?**
Öppna SRT-filen i Anteckningar eller ett undertextprogram. Sist i filen står till exempel `Synkad med Text Sync 2.4.46`. Raden visas bara i en tiondels sekund, strax efter sista repliken, så den märks knappt i filmen. Den läggs också in i MKV-kopian. Öppnar du filen i Text Sync igen visas raden inte i listan, och du får aldrig två.

**Kommer programmet ihåg fönstrets storlek?**
Ja. Storlek, plats och om fönstret var maximerat sparas när du stänger programmet.

**Fönstret är litet och jag ser inte tidslinjen.**
När fönstret är lågt, till exempel på en bärbar dator, göms tidslinjen under listan så att listan får plats. Gör fönstret högre så kommer den tillbaka. Är fönstret ännu lägre får du en rullist till höger, och raden med **Spara SRT…** ligger alltid kvar längst ner.

**Kan jag söka i texten?**
Ja. Skriv i rutan **Sök** ovanför listan, eller tryck **Ctrl+F**. Programmet letar i både den synkade texten och referensen och markerar första träffen. **Enter** hoppar till nästa träff och **Skift+Enter** till föregående. Det går också att klicka **Föregående** och **Nästa**. **Esc** tömmer rutan. Sökningen gäller raderna som listan visar, så klicka **Visa alla rader** om du saknar en träff.

**Kan jag se och höra om texten stämmer med filmen?**
Ja. Klicka på **▶** längst till vänster på en rad i listan (eller markera raden och tryck **P**). Efter några sekunders förberedelse spelas stället i ett eget fönster med texten ovanpå. Du ser texten som den är just nu, även det du inte har sparat. Under bilden finns:
- **Från början**, **◀◀ 5 s**, **Paus** och **5 s ▶▶**. Du kan också klicka eller dra i reglaget. Det gröna strecket visar var raden ligger. Fönstret står kvar när klippet är slut, så att du kan hoppa tillbaka.
- **Text:** din text, originaltexten (till exempel engelska) eller båda. Då står originaltexten överst, i gult. Originaltexten är den som står under Referens i listan. Gjordes synken mot ljudet utan Whisper finns ingen originaltext, och då är knapparna grå.
- **Längd:** 3 till 60 sekunder före och efter raden. Längre klipp tar längre tid att förbereda.
- **Ljud:** volymen. Längden och volymen sparas till nästa gång.

Tangenter: mellanslag = paus, vänsterpil och högerpil = hoppa 5 sekunder, Home = från början, T = växla text, pil upp och ner = volym, **Esc** = stäng.
- Du behöver inga extra codecs. Programmet gör ett litet klipp i ett format som Windows kan spela, vilket format filmen än har. I Windows N, som saknar mediespelaren, eller om den inte fungerar, används en enklare spelare utan knappar.
- Öppnar du **Ändra rad** medan filmen spelas pausas den.
- Första gången frågar programmet om det får hämta gratisverktyget ffmpeg (cirka 110 MB), om det inte redan finns.
- Är referensen en SRT-fil letar programmet efter filmen i samma mapp. Hittar det ingen får du välja filmen.
- Blockerar Smart App Control verktyget går uppspelningen inte att använda på den datorn.

**Programmet varnar för att texten hör till ett annat avsnitt.**
Filnamnen pekar på olika avsnitt, till exempel S04E02 i textens namn och S04E01 i filmens, eller så är texterna mycket olika långa. Kontrollera att du har valt rätt filer. Är du säker klickar du **Synka ändå**.

**Texten har [MUSIK], (skrattar) och namn som JOHN: före replikerna. Kan de tas bort?**
Ja. Klicka **Inställningar…** längst upp till höger och kryssa i **Ta bort text för hörselskadade**. Då tas ljudbeskrivningar inom [hakparenteser] och (parenteser), rader med bara ♪ och talarnamn i versaler bort. Vanlig text i parentes mitt i en mening, till exempel "Han (min bror) kom hem", står kvar, och det gör sångtexter också. Rader utan sådant innehåll ändras inte alls. Namn skrivna med små bokstäver ("John:") tas inte bort.
- Under Metod står det vilka inställningar som är på, till exempel "Inställningar: text för hörselskadade tas bort".
- Kryssar du i rutan före synken tas texten bort innan synken. Det hjälper också synken mot filmens ljud. Resultatet säger hur många rader som ändrades och togs bort. Vill du ha tillbaka dem kryssar du ur rutan och synkar igen.
- Kryssar du i den efter synken rensas den synkade texten direkt. Statusraden säger hur många rader som ändrades och togs bort, och **Ctrl+Z** ångrar (rutan kryssas då ur igen).
- Originalfilen ändras inte förrän du sparar, och då sparas en kopia av originalet. Valet gäller tills du kryssar ur rutan, även nästa gång du startar programmet.

**Det står &amp;amp; eller andra konstiga koder i texten.**
Det är tecken som har kodats för webben och blivit kvar i filen. Text Sync gör alltid om dem till riktiga tecken när filen läses in (&amp;amp; blir &, &amp;quot; blir "). Raden under filnamnet i ruta 2 säger hur många rader som rättades. Du behöver inte göra något.

**Två texter syns samtidigt, den ena ovanpå den andra. Vad gör jag?**
När en rad är kvar medan nästa visas varnar Text Sync efter synken: **Två rader syns samtidigt på … ställen**. Raderna är märkta **≡** i listan.
- Håll muspekaren över en rad märkt ≡ för att se förslaget. Oftast slutar den första raden lite tidigare, precis när nästa börjar. Ibland börjar nästa rad lite senare, eller så slås två korta rader ihop till en, med replikstreck.
- Klicka **Rätta överlappningar** ovanför listan för att rätta alla på en gång. **Ctrl+Z** ångrar. Vill du bara rätta ett ställe högerklickar du på raden och väljer **Rätta överlappningen**.
- Går ett ställe inte att rätta säkert, till exempel två långa rader på exakt samma tid, säger varningen det. Dubbelklicka då på raden och ändra tiden eller texten själv.
- Klicka på rutan **≡ … överlappningar** i resultatet för att bara se de raderna.
- Låg raderna ovanpå varandra redan i din fil, till exempel en skylt under en replik, lämnar länken dem som de är. Vill du ändra dem högerklickar du på raden. En rad som visas överst i bilden räknas inte som överlappande med en längst ner.
- I **Hel säsong** rättas tiderna automatiskt där synken orsakade det, och det står i tipsrutan på avsnittet. Rader slås aldrig ihop där.
**Vad betyder ✎ framför radnumret?**
Raden rättades när filen lästes in: kodade tecken gjordes om till riktiga tecken, trasig formatering lagades, eller koder från webbsidor och andra undertextformat (`<br>`, `<p>`, `\N`, `{\i1}`) gjordes om till radbrytningar och vanlig kursiv. Håll muspekaren över raden för att se vad som stod i filen. Välj **Bara rättade rader** i **Visa** ovanför listan för att se alla sådana rader. Rader där ingen text blev kvar, till exempel en rad med bara `<i></i>`, tas bort helt och sparas inte.

**Min TV visar &lt;i&gt; och &lt;/i&gt; som text.**
Det är taggar för kursiv stil. De flesta spelare på datorn (VLC, Plex, Kodi) visar texten kursiv, men en del TV-apparater visar taggarna som de står. Klicka **Inställningar…** längst upp till höger och kryssa i **Ta bort kursiv och annan formatering**. Då tas kursiv, fetstil, understruken och genomstruken text, färger och typsnitt bort, liksom koder som `{\an8}` (text överst i bilden). Själva texten står kvar.
- Rutan gäller det som visas i listan, spelas upp och sparas. Kryssar du ur den kommer formateringen tillbaka, så du kan prova utan risk.
- Ändrar du texten på en rad för hand, eller slår ihop eller delar rader (via ett förslag eller med Dela rad…), medan rutan är ikryssad får de raderna inte tillbaka formateringen när du kryssar ur den. Ändrar du bara tiden behålls den.
- Är rutan inte ikryssad behålls formateringen. Trasig formatering lagas alltid vid inläsningen, till exempel en kursiv som aldrig avslutas. Raden under filnamnet i ruta 2 säger hur många rader som lagades.
- Vanlig text inom vinkelparenteser, till exempel "\<I morgon åker vi.\>", är inte formatering och står alltid kvar.
- Valet gäller tills du kryssar ur rutan, även nästa gång du startar programmet.

**Kan jag ändra, lägga till eller ta bort rader?**
Ja, i listan:
- **Dubbelklick** eller **Enter** ändrar text och tid.
- **Ctrl+D** delar raden i två, se nästa fråga.
- **Ctrl+R** synkar om de markerade raderna, se frågan efter den.
- **Insert** lägger till en rad.
- **Delete** tar bort de markerade raderna.
- **Ctrl+Z** ångrar, i flera steg.

Allt finns också i högerklicksmenyn. Ingenting ändras i filen förrän du sparar.

**Kan jag själv dela en rad i två, och välja var?**
Ja. Markera raden, högerklicka och välj **Dela rad…** (eller tryck **Ctrl+D**). Texten visas i en ruta. Klicka i texten där raden ska delas, eller flytta markören med piltangenterna. Från början står markören vid radbrytningen, om raden har en.
- Under texten står hur de två raderna blir, med tider. Ett ord delas aldrig: står markören mitt i ett ord delas raden före eller efter ordet.
- **Rad 2 börjar** är tiden då den första raden slutar och den andra börjar. Programmet uppskattar den efter hur lång text delarna har. Den vet inte när repliken sägs i filmen, så ändra tiden om den inte stämmer. Spela upp raderna med **▶** efteråt för att kontrollera.
- Ett ensamt replikstreck tas bort: "- Vart då? / - Hem." blir "Vart då?" och "Hem.".
- Klicka **Dela** eller tryck **Enter**. **Ctrl+Z** ångrar.

Texten går inte att ändra i den rutan. Använd dubbelklick på raden för det. Grå rader och förslagens rader (**→ blir**) går inte att dela.

**Min film har ingen textundertext alls.**
Synka mot filmens **ljud** i stället. Välj i listan **Referens** under filnamnet i ruta 1:
- **Ljud A – taldetektering:** snabbast, ungefär en minut. Den hittar var det pratas.
- **Ljud B – Whisper:** taligenkänning som hör vad som sägs. Den är säkrare men tar längre tid, särskilt utan NVIDIA-grafikkort.
- **Ljud A+B – kombinerat:** säkrast. Rekommenderas när verktygen finns.
- **Ljud C – text ur ljudet:** nytt. Whisper eller Parakeet (valet görs i Inställningar) skriver ner vad som sägs som en riktig undertext, och din text synkas mot den. Eftersom referensen då är en text fungerar förslagen om radindelning och betydelsejämförelsen, som inte går mot A, B och A+B. I ett provat avsnitt blev synken ungefär lika bra som med A+B.

Första gången laddar Text Sync ner de gratisverktyg som behövs. Programmet frågar först och visar hur stort det är. Vad som hämtas beror på valet i listan **Grafikkort**: cirka 1,4 GB med NVIDIA-grafikkort och cirka 0,6–0,7 GB med processorn. Medan det laddas ner behövs ungefär dubbelt så mycket ledigt utrymme. Finns det inte säger programmet till innan något hämtas. Efter en Whisper-synk kan du också spara den igenkända texten som en egen undertext med **Spara igenkänd text…**. Den är automatisk och kan innehålla fel.

**Jag har ingen undertext alls till filmen. Kan programmet skriva en?**
Ja, på filmens eget språk. Dra in filmen i ruta 1 och klicka **Skapa text ur ljudet (film utan text)…** under listan Referens. Programmet lyssnar på filmen och skriver ner vad som sägs, och delar in det i undertextrader om högst två rader à 42 tecken.

I **Inställningar** väljer du vad som lyssnar, under **Text ur ljudet skrivs med**:
- **Parakeet** (förvalt): ungefär tre minuter per avsnitt utan grafikkort. Klarar 25 europeiska språk, bland annat svenska, norska, danska, finska, engelska, tyska, franska och spanska. I ett provat engelskt avsnitt hörde den fler repliker än Whisper, och tiderna blev något bättre. Första gången frågar programmet om det får hämta Parakeet (cirka 490 MB).
- **Whisper:** över 90 språk. Ungefär en och en halv minut per avsnitt med NVIDIA-grafikkort, och ungefär lika lång tid som filmen utan. Välj den för språk som Parakeet inte klarar.
- Texten visas i listan och ligger i ruta 2 som "Text ur filmens ljud". Ingenting är sparat än. **Synka** är grå, eftersom texten redan går i takt. Väljer du något annat i listan Referens eller läser in en ny fil försvinner texten. Är den inte sparad frågar programmet först.
- **Läs igenom den.** Whisper hör fel ibland, särskilt namn, och kan missa korta repliker. Dubbelklicka på en rad för att rätta den, och klicka **▶** för att höra stället i filmen.
- **Röda rader** ligger där taldetekteringen inte hittade något tal. Kontrollera dem först (**F3** hoppar till nästa).
- Klicka **Spara SRT…**. Filen föreslås som `Filmnamn.en.srt` (språkkoden följer språket som talas), så att spelaren hittar den. Finns den filen redan föreslås `Filmnamn.whisper.en.srt`. En text ur ljudet skriver aldrig över en fil: väljer du en som finns får du välja ett annat namn.

Programmet översätter inte. En engelsk film får engelsk text. När du sedan synkar en svensk SRT mot samma film och väljer **Ljud C** i listan Referens används texten du rättade och sparade, inte Whispers orättade. Under **Detaljer** står vilken som användes.

**Kan Whisper kontrollera att filmens engelska textspår går i takt?**
Ja. Välj "Spår N … + Whisper-kontroll" i listan **Referens**. Whisper lyssnar ord för ord, och delar av textspåret som ligger mer än ungefär 1 s fel rättas innan din svenska text synkas. Under **Detaljer** i resultatet står hur mycket som kontrollerades och vad som rättades. Välj grafikkort i listan bredvid.
- **Där inget hördes lyssnar Whisper en gång till**, bara på de ställena. Med NVIDIA-grafikkort tar hela kontrollen ungefär 2–3 minuter per avsnitt och upp till tio minuter för en lång film, första gången.
- **Har filmen också bildbaserad text** (från Blu-ray eller dvd) på ett annat språk får dess tider hjälpa till, även i scener där inget hördes. Då läses hela filmen en gång till, och det kan ta några minuter. Under **Detaljer** står hur många rader som rättades så.
- Rader som inget talar för att flytta lämnas som de är. Alla fel går därför inte att hitta.

**Filmen har ingen engelsk text, men jag har en engelsk SRT som inte går i takt. Kan den användas?**
Ja. Klicka **Lägg till undertext på filmens originalspråk…** under filnamnet i ruta 1, eller dra in filmen och båda SRT-filerna samtidigt. Den svenska texten hamnar i ruta 2 och den engelska blir originaltext. Den engelska synkas först mot filmens ljud och kontrolleras ord för ord med Whisper. Sedan synkas den svenska mot den. Den synkade engelska texten kan du spara med **Spara synkad originaltext…**. SRT-filen måste vara på samma språk som filmens ljud.
- **När hjälper det?** Mest när filmen inte har någon egen text. Då finns annars bara ljudet att synka mot, och det är mindre säkert. Programmet visar ett tips i ruta 1 när du öppnar en sådan film, och i resultatet om synken blev osäker. I Hel säsong står tipset på avsnittet.
- **Går det för en hel säsong?** Ja. Lägg de engelska filerna i samma mapp (eller en undermapp) med avsnittsnummer och språkkod i namnet, till exempel `Serie.S01E01.en.srt`. Programmet använder dem automatiskt för avsnitt utan egen text. Du kan också markera ett avsnitt och välja filen med **Originaltext…**. Då används den även om filmen har egen text. Det kräver Whisper. Går texten inte att använda, till exempel för att den är på fel språk, synkas avsnittet ändå och det står på raden.
- **Den engelska filen hittas inte?** Då saknar namnet troligen språkkod (`.en`). Döp om filen, eller välj den med **Originaltext…**.
- **När behövs det inte?** När filmen redan har en text i takt, som vanlig text eller som bilder från Blu-ray eller dvd.

**Filmen har flera ljudspår (till exempel dubbning eller kommentarspår).**
Då visas listan **Ljudspår** under filnamnet i ruta 1 när du synkar mot ljudet eller använder Whisper-kontroll. Engelska väljs först, annars filmens standardspår, men aldrig ett kommentarspår eller syntolkning om det finns något annat. Välj spåret där skådespelarna pratar filmens originalspråk.

**Varför syns inte mitt grafikkort i listan Grafikkort?**
Whisper kan bara använda NVIDIA-grafikkort från ungefär 2014 och senare, med minst 2 GB minne och en drivrutin från december 2022 eller senare (version 527). Uppdatera drivrutinen från NVIDIA:s webbplats. Annars körs Whisper på processorn, vilket tar längre tid. Står det under synken att grafikkortet inte gick att använda körs Whisper på processorn automatiskt.

**Vilken dator behöver jag, och vilken språkmodell används?**
Windows 10 eller 11 (64 bitar) räcker för att synka mot en undertext. För synk mot filmens ljud rekommenderas 8 GB minne, 4 GB ledigt på disken medan verktygen hämtas och ett NVIDIA-grafikkort med minst 4 GB minne (GTX 900 eller nyare). Kort med 2 GB kan räcka, men då får inga andra tunga program vara igång.

Programmet väljer själv:
- **NVIDIA-grafikkort med minst 2 GB minne:** den större språkmodellen (large-v3-turbo), på grafikkortet. En film på två timmar tar ungefär fyra minuter att lyssna igenom med ett RTX A2000.
- **Snabb processor (16 trådar och 16 GB minne eller mer):** samma modell, på processorn.
- **Andra datorer:** den mindre modellen (small), på processorn.
- Är en språkmodell redan hämtad används den. Är grafikkortets minne upptaget av till exempel ett spel körs Whisper på processorn den gången.

Under **Inställningar**, **Din dator och systemkrav**, står vad som gäller på din dator.

**Kan programmet jämföra vad raderna betyder, inte bara när de visas?**
Ja, som ett val. Klicka **Inställningar** och kryssa i **Jämför också vad raderna betyder**. Efter den vanliga synken paras då varje rad ihop med den rad i referenstexten som betyder samma sak, till exempel "Var är han?" med "Where is he?". Visar flera rader i följd att texten ligger fel flyttas de dit. Rader som redan ligger rätt rörs inte.
- Det fungerar bara när referensen är en text (filmens textspår eller en SRT), inte mot filmens ljud.
- Första gången frågar programmet om det får hämta två gratisverktyg, cirka 440 MB: llama.cpp och språkmodellen bge-m3. Svarar du nej synkas texten som vanligt, och rutan kryssas ur.
- Det tar längre tid första gången en text synkas. Nästa gång går det direkt.
- Vad jämförelsen gjorde står i resultatet, i rutan som börjar med **Betydelse:**, till exempel "9 rader flyttade – bättre". Under **Detaljer** står hur många rader som börjar i takt med referensen med den vanliga synken och med jämförelsen.
- Rader som jämförelsen flyttade är märkta **⇄** i listan. Håll muspekaren över raden för att se tiden i den vanliga synken. Välj **Bara rader som betydelsejämförelsen flyttar** i **Visa** för att se bara dem.
- Länken **Visa den vanliga synken** ovanför listan byter tillbaka till synken utan jämförelsen, och samma länk byter tillbaka igen. Det du ser är det som sparas. Ctrl+Z ångrar bytet.
- Korta rader som "Ja." och "Okej." jämförs inte, eftersom de säger för lite.
- Det tar ungefär en halv minut per avsnitt första gången.
- Den gör tre saker: flyttar stycken där flera rader i följd ligger fel, lägger enskilda rader på den tid då referensens rad börjar, och föreslår att repliker flyttas mellan rader när referensen har delat dem annorlunda.
- **Flytta?** är ett sådant förslag (blå rader). Exempel: står "- Han är polis." sist i en rad, men referensen har "He's a cop." först i nästa rad, föreslår programmet samma indelning som referensen. Under förslaget står hur raderna blir (→ blir). Högerklicka för att godkänna eller avvisa, eller klicka **Godkänn alla förslag**. Kursiv i de raderna försvinner när förslaget godkänns.
- En rad flyttas inte om den då skulle bli för kort för att hinna läsas, eller om den börjar mitt i en mening.
- Funktionen är ny och bara utprovad på en film. Kontrollera resultatet, och kryssa ur rutan om det blir sämre.
- Blockerar Smart App Control verktyget görs synken som vanligt, och resultatet säger att jämförelsen inte kunde göras.

**Hur tar jag bort verktygen för ljudsynk och betydelsejämförelsen?**
De ligger i mappen `tools` i `%LOCALAPPDATA%\TextSync` och tar cirka 0,6–1,4 GB för ljudsynken och 0,5 GB för betydelsejämförelsen. Stäng Text Sync, skriv `%LOCALAPPDATA%\TextSync` i adressfältet i Utforskaren och tryck Enter. Ta sedan bort mappen `tools`. Mappen `cache`, med sparade analyser av ljudet och texterna, kan också tas bort. Verktygen laddas ner igen nästa gång de behövs, efter att programmet har frågat.

**Fungerar ljudsynk på korta klipp?**
Bäst på hela filmer och avsnitt. På korta klipp, som 10 minuter, kan synken hamna fel, eftersom det pratas nästan hela tiden. Kontrollera resultatet i listan.

**Skickas filmens ljud någonstans?**
Nej. Allt körs på din egen dator. Internet behövs bara första gången, för att hämta verktygen. Vid start frågar programmet också GitHub om det finns en nyare version (se nästa fråga). Då skickas ingenting om dina filer, bara vilken version av Text Sync du har.

**Det står att det finns en ny version. Vad gör jag?**
Varje gång programmet startas kontrollerar det om en nyare version finns på GitHub. Finns det en visas en rad under rutorna för filerna, och under den står kort vad som är nytt i den senaste versionen. Klicka **Vad är nytt?** för att se allt som har ändrats sedan din version.
- **Är programmet installerat** klickar du **Uppdatera nu** och svarar **Ja** om Windows frågar. Programmet hämtar den nya versionen, kontrollerar den, stänger sig och öppnas igen när det är klart. Har du en undertext som inte är sparad frågar det först. Går något fel har du kvar den version du hade.
- **Kör du utan att installera** klickar du **Ladda ner**, så hämtar webbläsaren den nya filen (`TextSync-<version>.exe`). Stäng Text Sync och starta den nya filen. Klicka **Installera** där, så räcker ett klick nästa gång. Visas inte frågan finns länken **Installera…** längst ner till höger. Varnar Windows: klicka **Mer information** och sedan **Kör ändå**.
- Inställningarna följer alltid med.
- **Inte nu** döljer raden tills programmet startas nästa gång.
- Utan internet händer ingenting. Programmet fungerar som vanligt.

**Var ser jag vad som är nytt i programmet?**
Klicka **Nyheter** längst ner till höger, bredvid Hjälp. Fönstret visar vad som är ändrat i varje version, den nyaste först. Versioner som är nyare än din är märkta **(ny)**, och din egen **(den du har)**. Finns en nyare version har fönstret knappen **Uppdatera** (eller **Ladda ner**, om programmet inte är installerat).
- Texten hämtas från GitHub, så internet behövs. Går det inte säger programmet det.
- Finns en ny version står det också kort vad som är nytt i raden under rutorna för filerna, med länken **Vad är nytt?**.

**Min film har bara bildbaserade undertexter (PGS från Blu-ray, eller VobSub från dvd).**
Dra in filmen som vanligt. Programmet väljer det engelska bildspåret som referens, och läser texten ur bilderna när du klickar **Synka**. Det tar ungefär en minut första gången för en stor film, sedan är texten sparad. Du kan också dra in en `.sup`-fil (Blu-ray) eller ett filpar `.idx` + `.sub` (dvd). Dvd-filerna ska ha samma namn och ligga i samma mapp. Har de flera språk väljs språket i listan **Referens**.
- I listan **Referens** väljer du hur bildtexten används: spåret självt (tider och text), **bara tiderna** (ingen textigenkänning), eller spåret med **+ Whisper-kontroll** där programmet också lyssnar på talet och rättar de delar som inte går i takt. Whisper-kontroll finns bara när texten ligger inne i filmen. Den finns också i **Hel säsong**.
- Tiderna i spåret är exakta, så synken blir lika säker som mot en vanlig text.
- Texten läses med textigenkänningen som finns i Windows 10 och 11. Ingenting laddas ner och ingenting lämnar datorn. Enstaka ord kan bli fel lästa, men det påverkar inte synken. Bilderna på en dvd är mindre och suddigare än på Blu-ray, så där blir fler ord fel, särskilt i kursiv text.
- Saknar Windows textigenkänning för språket säger programmet det i ruta 1. Lägg till språket i Windows: **Inställningar → Tid och språk → Språk och region → Lägg till ett språk**, och ta med **Optisk teckenläsning** om det alternativet visas. Synken fungerar ändå, med bara tiderna. Då görs inga förslag om radindelning och ingen betydelsejämförelse.
- **Spara bildtexten som SRT…** sparar den lästa texten som en egen fil.
- Dras bildtextfilen in tillsammans med filmen används filmen som referens, och programmet säger det. Dra in bildtexten utan filmen om den ska vara referens.
- Själva dvd-skivan (VOB-filer) går inte att läsa direkt. Gör en MKV av den först, till exempel med MakeMKV.

**Hela undertexten är skriven med STORA BOKSTÄVER. Kan den rättas?**
Ja. Länken **Texten har bara stora bokstäver. Rätta…** visas i ruta 2. Programmet gör om till små bokstäver, med stor bokstav först i meningen och i namn, städer och förkortningar som FBI.
- Rätta helst **efter synken**. Då hämtas namnen ur referensen, och Ctrl+Z ångrar.
- Rättar du före synken tar **Ångra** tillbaka texten, och du kan spara direkt med **Spara texten utan synk…**.
- Är bara några rader skrivna så: markera dem, högerklicka och välj **Rätta stora bokstäver**.
- Ovanliga namn som inte finns i referensen kan få liten bokstav, och namn som också är vanliga ord (Mark, Matt) kan bli fel. Titta igenom texten.
- I **Hel säsong** kryssar du i **Rätta stora bokstäver** ovanför listan. Bara undertexter som är skrivna så ändras, och namnen hämtas ur filmens text. Används filmens ljud eller bara tiderna finns ingen text att hämta namn ur, och då kan ovanliga namn få liten bokstav.

**Kan Claude hjälpa till?**
Ja, om du vill. Allt i programmet fungerar utan. Har du ett Claude-konto med prenumeration kan Claude göra två saker noggrannare: rätta texter med bara stora bokstäver, och rätta läsfel i bildtext. Slå på det under **Hjälp av Claude** i Inställningar. Båda är avstängda från början.
- Det går genom programmet **Claude Code**, som du installerar och loggar in i själv. Knappen i Inställningar öppnar ett fönster för det. Text Sync ser aldrig ditt lösenord.
- Undertexternas text skickas till Anthropic, aldrig filmen eller filnamn. Användningen räknas på ditt eget konto. En hel film är ungefär tio frågor.
- Svar som ändrar något annat än de ska används inte. Går det inte att nå Claude, eller är gränsen för prenumerationen nådd, säger programmet det och använder de egna reglerna.
- Synken görs alltid på datorn, inte av Claude.

**Bokstäverna ser konstiga ut (t.ex. "Ã¥" i stället för "å", eller fel tecken på ryska och polska).**
Välj rätt **Teckenkodning** i ruta 2. Västeuropeisk passar svenska och engelska, Centraleuropeisk passar polska och tjeckiska, och Kyrillisk passar ryska.

**Kan jag använda programmet utan mus?**
Ja. Tab flyttar mellan fälten och Alt + understruken bokstav trycker på en knapp, till exempel Alt+S för Synka. I tidslinjen flyttar piltangenterna och + och − zoomar. Programmet följer också Windows högkontrastläge.

**Allt är lite för tidigt eller för sent.**
Ändra **Extra justering**. 500 betyder en halv sekund senare och −500 en halv sekund tidigare.

**Kan programmet skriva över mina filer?**
Nej. Text Sync skriver aldrig över en fil. Finns `Filmnamn.sv.srt` redan sparas den synkade texten som `Filmnamn.synkad.sv.srt`, nästa gång som `Filmnamn.synkad2.sv.srt`, och så vidare. Väljer du själv ett namn som finns säger programmet det och låter dig välja ett annat. Det gäller Spara SRT…, Lägg in i MKV…, texter ur ljudet och Hel säsong.

Följden är att den gamla filen ligger kvar. Spelare som VLC, Plex och Kodi visar då två svenska texter för filmen: välj den med "synkad" i namnet, eller ta själv bort den gamla filen när du har sett att den nya är bra. Programmet säger till när det händer: efter **Spara SRT…** står det i statusraden, och länken **Visa den gamla filen** öppnar mappen med filen markerad. I **Hel säsong** står det "gamla filen kvar" på raden, och knappen **Visa gamla filen** gör samma sak.

**Jag skrev över min originalfil i en äldre version.**
Till och med version 2.4.16 skrev programmet över filen och lade originalet i mappen `Text Sync original` bredvid filen. Det finns kvar där.

**"Lägg in i MKV" säger att MKVToolNix behövs.**
Installera gratisprogrammet MKVToolNix. Det behövs bara för den knappen. Det räcker oftast att spara SRT-filen.

**Något gick fel.**
Klicka **Hjälp** och öppna loggmappen. Skicka `log.txt` till den som gav dig programmet.

**Några rader ligger fel fast resten stämmer. Kan jag synka om bara dem?**
Ja. Markera raderna i listan (klicka på den första och Skift+klicka på den sista), högerklicka och välj **Synka om markerade rader** (eller tryck **Ctrl+R**).
- Raderna flyttas tillsammans, lika mycket, till det läge där de passar referensen bäst. De kan flyttas högst 20 sekunder och går aldrig in i raderna före och efter. Raderna du inte har markerat rörs inte.
- När referensen är en text delas och slås de markerade raderna sedan ihop som referensens rader, på samma sätt som när du godkänner förslag. Det görs även när rutan **Föreslå radindelning som referensen** inte är ikryssad. Mot ljud flyttas bara tiderna.
- Markerar du rader på flera ställen flyttas varje ställe för sig.
- Statusraden säger hur mycket raderna flyttades och hur många som delades eller slogs ihop. Ligger de redan rätt ändras ingenting. **Ctrl+Z** ångrar allt i ett steg.
- Spela upp en av raderna med **▶** efteråt för att kontrollera.
