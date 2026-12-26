# Izvještaj – Projektni zadatak II (Verifikacija i validacija softvera)

Ime i prezime studenta: Nerina Čengić

Broj indeksa: 19529

Tim / Grupa: 1 / 2

Analizirana metoda: `OglasRadnoMjestoController.Detalji(int id)`

## 0. Proširenje metode

Originalna metoda je imala CC 35 i MI 45 u Code Metrics alatu (ručno V(G) = 7), pa je po složenosti već ispunjavala uslov. Uglavnom je samo mapirala podatke i nije imala preračunavanje, zato je proširena prije početka rada (commit `3ab43a4`):

* **Brojanje prijava po statusu:** `switch` u postojećoj `foreach` petlji broji prihvaćene, odbijene i prijave na čekanju.
* **Prosječna ocjena prijavljenih majstora:** ocjene se sabiraju u petlji, a zbir se dijeli brojem prijava samo ako prijava ima.
* **Preračunavanje:** preostala mjesta = `BrojIzvrsilaca` − prihvaćene (ne manje od 0), prosječan prihod = (`MinPrihod` + `MaxPrihod`) / 2.

Rezultati su dodani kao šest novih polja u `OglasRadnoMjestoDetaljiViewModel`, a pogled `Detalji.cshtml` koristi `PreostalaMjesta` umjesto vlastitog računanja. Nakon proširenja metoda ima CC 41 i MI 38 (ručno V(G) = 11), i to je početno stanje za sve naredne sekcije.

# 1. McCabe metrika i kontrolni graf

Početni Git commit hash (baseline): `3ab43a4d1c4ed30bfe38dc6147b8eed0f2ce45c9`

## Tumačenje grafa

| Čvor | Značenje |
|---|---|
| N1, N28 | Početak i kraj metode |
| N2 | Dohvat oglasa |
| N3 | Da li je oglas null |
| N4 | return NotFound() |
| N5 | ID trenutnog korisnika, vlasnik, brojači i lista DTO |
| N6 | Da li postoji kolekcija prijava |
| N7 | Uslov petlje foreach |
| N8 | switch po statusu prijave |
| N9–N11 | Uvećanje odgovarajućeg brojača |
| N12 | Spajanje grana switcha, ocjena i dodavanje PrijavaDto |
| N13 | Spajanje nakon petlje, broj prijava |
| N14–N16 | Ternarni izraz za prosječnu ocjenu |
| N17 | Preostala mjesta, prosječan prihod i polja ViewModela |
| N18–N20 | JeVlasnik (operator \|\|) |
| N21–N23 | MozeApplicirati (operator &&) |
| N24–N26 | VecApplicirao |
| N27 | return View(vm) |

Dijamant je odluka, a labela na grani je njen ishod (Da/Ne ili case). N3 je rani izlaz: ako oglas ne postoji, tok ide N4 → END i ostatak metode se ne izvršava. Kod foreach petlje grana Da iz N7 ulazi u tijelo, N12 se vraća na N7, a grana Ne ide na N13. N13 spaja izlaz iz petlje i slučaj Prijave == null.

Switch ima četiri izlaza. Sve grane se spajaju u N12 jer se ostatak tijela petlje izvršava za svaku prijavu, a default ide direktno u N12. Zaseban prazan čvor spajanja nije potreban, jer tu ulogu ima prvi zajednički blok.

Operatori ?. i ?? nisu modelirani kao odluke (u skladu sa zadatkom), nego su dio bloka u kojem se nalaze. Izuzetak je N24: zadatak traži odluku za VecApplicirao, iako u kodu tu postoje samo ?., ?? i LINQ Any.

## McCabe proračun

N = 28, E = 37, pa je **V(G) = 37 − 28 + 2 = 11**.

Provjera: P + 1 = 10 + 1 = 11. Predikati: N3, N6, N7, N8 (broji se kao 3), N14, N18, N21, N24.

- switch s četiri izlaza doprinosi 3 (broj izlaza − 1).
- Ternarni operator, || i && doprinose po 1.
- await ne pravi granu u izvornom kodu i ne broji se.
- Lambde u Select, Where i Any nisu razložene.
- Bez odluke N24 bilo bi V(G) = 10. Kad bi se svako od 31 pojavljivanja ?. i ?? brojalo kao odluka (umjesto N24), bilo bi V(G) = 41.

## 1.1. Poređenje ručnog proračuna i IDE alata

### Metrike koje računa Visual Studio Code Metrics

- **Maintainability Index (MI)** — indeks održavanja na skali 0–100; veća vrijednost znači kod koji je lakše održavati. Visual Studio ga boji zeleno (20–100, dobra održivost), žuto (10–19, umjerena) i crveno (0–9, loša).
- **Cyclomatic Complexity (CC)** — broj linearno nezavisnih putanja kroz metodu, odnosno broj odluka + 1. Manja vrijednost znači jednostavniju metodu i manje potrebnih testova (1–10 dobro, 11–20 umjereno, > 20 loše).
- **Depth of Inheritance** — broj klasa u lancu nasljeđivanja do vrha hijerarhije; odnosi se na klasu, pa metoda ima istu vrijednost kao klasa u kojoj se nalazi.
- **Class Coupling** — broj različitih tipova (klasa, interfejsa, struktura) koje metoda koristi; veća vrijednost znači veću zavisnost od ostatka sistema (orijentaciono < 10 dobro, 10–40 umjereno, > 40 loše; 40 je prag upozorenja CA1506).
- **Lines of Source Code / Lines of Executable Code** — broj linija izvornog koda, odnosno broj linija koje se stvarno izvršavaju (bez praznih linija, komentara i deklaracija). Za LOC se u izvještaju koristi **Lines of Executable Code**, jer ne zavisi od formatiranja.

Visual Studio računa MI iz Halsteadovog volumena (HV), ciklomatske složenosti (CC) i broja linija koda (LOC), skalirano na 0–100:

`MI = MAX(0, (171 − 5,2 · ln(HV) − 0,23 · CC − 16,2 · ln(LOC)) · 100 / 171)`

Zato na MI najviše utiču veličina metode (LOC) i količina operatora i operanada (HV), a manje sama složenost: dodavanje linija može smanjiti MI i kada CC ostane isti, a refaktoring koji skrati metodu ga obično poveća.

### Pokretanje analize, korak po korak

1. Otvoriti solution (`PopravkaBa.slnx`) u Visual Studiju i uraditi **Build → Build Solution** (metrike se računaju nad uspješno kompajliranim kodom).
2. U **Solution Exploreru** selektovati projekat **`PopravkaBa.Web`** (Visual Studio 2026 računa metrike za izabrani projekat; u starijim verzijama postoji i `Analyze → Calculate Code Metrics`).
3. Otvoriti **View → Other Windows → Code Metrics**.
4. U prozoru Code Metrics kliknuti **Calculate Code Metrics for Selection** (prva ikonica lijevo) i sačekati da se računanje završi.
5. U stablu `Hierarchy` razviti `PopravkaBa.Web → PopravkaBa.Web.Controllers → OglasRadnoMjestoController → Detalji()` (Filter može pomoći, ali nije obavezan).
6. Vrijednosti prepisati u tabelu 1.1 i napraviti screenshot. Code Metrics se ne osvježava sam — nakon svake izmjene koda treba ponovo uraditi Build i Calculate Code Metrics.

### Poređenje vrijednosti

| Metrika | Ručni proračun | Rezultat IDE alata (Code Metrics) | Napomena / Razlika |
|---|---|---|---|
| Ciklomatska kompleksnost V(G) | 11 | 41 | Razlika je posljedica toga što Visual Studio kao grane broji i `?.`, `??`, `&&`, `\|\|`, `?:` i lambda uslove, koje ručni CFG ne prikazuje kao zasebne odluke. |
| Broj linija koda (LOC) | - | 28 | **Lines of Executable Code = 28**; Lines of Source Code = 95 (u tabeli se koristi executable LOC). |
| Indeks održavanja (MI) | - | 38 | Red metode `Detalji`; vrijednost 20–100 znači dobru održivost. |
| Dubina nasljeđivanja / Coupling | - | 3 / 33 | Depth of Inheritance = 3 (red klase `OglasRadnoMjestoController`); Class Coupling = 33 (red metode `Detalji`; na nivou klase je 56). |

## 1.2. Kontrolni graf i IDE Code Metrics

Rukom nacrtan CFG (draw.io izvor: [cfg-detalji.drawio](dodatak-izvjestaju/Nerina/cfg-detalji.drawio)):

![Kontrolni graf toka metode Detalji](dodatak-izvjestaju/Nerina/slike/cfg-detalji.png)

Screenshot IDE Code Metrics:

![IDE Code Metrics za metodu Detalji](dodatak-izvjestaju/Nerina/slike/code-metrics-detalji.png)

Zbog petlje je broj svih mogućih putanja neograničen. Ovdje je 11 linearno nezavisnih i izvodivih putanja, koje zajedno prolaze sve ivice.

**P1: Oglas ne postoji**
N1 → N2 → N3 → N4 → N28 (END)
Očekivano: NotFound.

**P2: Prijave == null, anonimni korisnik**
N1 → N2 → N3 → N5 → N6 → N13 → N14 → N16 → N17 → N18 → N20 → N21 → N23 → N24 → N26 → N27 → N28 (END)
Očekivano: prosjek 0; JeVlasnik, MozeApplicirati, VecApplicirao = false.

**P3: Prazna lista, 0 iteracija**
N1 → N2 → N3 → N5 → N6 → N7 → N13 → N14 → N16 → N17 → N18 → N20 → N21 → N23 → N24 → N26 → N27 → N28 (END)
Očekivano: isto kao P2, Prijave prazna.

**P4: Jedna prijava Prihvaceno**
N1 → N2 → N3 → N5 → N6 → N7 → N8 → N9 → N12 → N7 → N13 → N14 → N15 → N17 → N18 → N20 → N21 → N23 → N24 → N26 → N27 → N28 (END)
Očekivano: brojPrihvacenih = 1.

**P5: Jedna prijava NaCekanju**
N1 → N2 → N3 → N5 → N6 → N7 → N8 → N10 → N12 → N7 → N13 → N14 → N15 → N17 → N18 → N20 → N21 → N23 → N24 → N26 → N27 → N28 (END)
Očekivano: brojNaCekanju = 1.

**P6: Jedna prijava Odbijeno**
N1 → N2 → N3 → N5 → N6 → N7 → N8 → N11 → N12 → N7 → N13 → N14 → N15 → N17 → N18 → N20 → N21 → N23 → N24 → N26 → N27 → N28 (END)
Očekivano: brojOdbijenih = 1.

**P7: Jedna prijava s drugim statusom (npr. Aktivan)**
N1 → N2 → N3 → N5 → N6 → N7 → N8 → N12 → N7 → N13 → N14 → N15 → N17 → N18 → N20 → N21 → N23 → N24 → N26 → N27 → N28 (END)
Očekivano: sva tri brojača 0.

**P8: Dvije prijave s drugim statusom**
N1 → N2 → N3 → N5 → N6 → N7 → N8 → N12 → N7 → N8 → N12 → N7 → N13 → N14 → N15 → N17 → N18 → N20 → N21 → N23 → N24 → N26 → N27 → N28 (END)
Očekivano: BrojPrijava 2, prosjek = zbir / 2.

**P9: Vlasnik oglasa, Prijave == null**
N1 → N2 → N3 → N5 → N6 → N13 → N14 → N16 → N17 → N18 → N19 → N21 → N23 → N24 → N26 → N27 → N28 (END)
Očekivano: JeVlasnik = true.

**P10: Majstor koji nije vlasnik, Prijave == null**
N1 → N2 → N3 → N5 → N6 → N13 → N14 → N16 → N17 → N18 → N20 → N21 → N22 → N24 → N26 → N27 → N28 (END)
Očekivano: MozeApplicirati = true.

**P11: Majstor koji je već prijavljen**
N1 → N2 → N3 → N5 → N6 → N7 → N8 → N10 → N12 → N7 → N13 → N14 → N15 → N17 → N18 → N20 → N21 → N22 → N24 → N25 → N27 → N28 (END)
Očekivano: MozeApplicirati = true, VecApplicirao = true.

### Ostale kombinacije

- Više prijava s različitim statusima: segment N8 → (N9, N10, N11 ili direktno) → N12 → N7 ponavlja se za svaku prijavu.
- Administrator koji nije vlasnik: N18 → N20, JeVlasnik = true.
- Majstor koji je vlasnik: N21 → N22, ali je MozeApplicirati = false.
- Neizvodivo: za null ili praznu listu ne može se proći N14 → N15 niti N24 → N25. Nakon barem jedne iteracije ne može se proći N14 → N16.

## Testovi

| Putanja | Unit test |
|---|---|
| P1 | `Detalji_NepostojeciOglas_VracaNotFound` |
| P2 | `Detalji_PrijaveNull_AnonimniKorisnik_SveZastaviceFalse` |
| P3 | `Detalji_UlogaKorisnika_OdredjujeMozeLiSePrijaviti` (`k1`, `Klijent`) |
| P4 | `Detalji_JednaPrihvacenaPrijava_BrojiPrihvacenu` |
| P5 | `Detalji_JednaPrijavaNaCekanju_BrojiNaCekanju` |
| P6 | `Detalji_JednaOdbijenaPrijava_BrojiOdbijenu` |
| P7 | `Detalji_PrijavaSaStatusomVanTriKategorije_NeUvecavaBrojace` |
| P8 | `Detalji_DvijePrijaveSaDrugimStatusom_RacunaProsjek` |
| P9 | `Detalji_OglasBezListiPrijavaIUvjeta_VracaPrazneListe` |
| P10 | `Detalji_MajstorNijeVlasnik_PrijaveNull_MozeApplicirati` |
| P11 | `Detalji_MajstorSePrijavio_OznacavaDaJeVecPrijavljen` |
## 1.3. Diskusija kvaliteta koda

Ručno izračunata V(G) = 11 je na granici umjerene složenosti (11–20), dok Visual Studio sa CC = 41 svrstava metodu u visoko složenu (preko 20), prvenstveno jer kao odluke broji i `?.`, `??`, lambde i svaki `case` switch-a, pa metoda zahtijeva mnogo testova. Iako su MI = 38 (dobra održivost), Depth of Inheritance = 3 (nizak) i Class Coupling = 33 (umjerena zavisnost, 10–40), metoda radi previše stvari — dohvat, petlju sa statistikom, računanje i mapiranje u ViewModel — pa je održavanje otežano. Izdvajanje mapiranja i statistike prijava u pomoćne metode ili servis snizilo bi CC i olakšalo testiranje, uz zadržavanje iste poslovne logike.

---

# 2. White-box testiranje

Git commit hash sa implementiranim testovima: `3ab43a4d1c4ed30bfe38dc6147b8eed0f2ce45c9`

Odabrana metoda je `OglasRadnoMjestoController.Detalji(int id)`. Metoda sadrži rano izlaženje (`oglas is null`), provjeru kolekcije, `foreach` petlju, `switch` sa četiri izlaza, ternarni izraz i složene uslove (`||`, `&&`), pa su primjenjive sve tehnike iz taba. Ručno izračunata ciklomatska kompleksnost je `V(G) = 11` (detalji u `mccabe-detalji.md`), a bazni skup čini 11 nezavisnih putanja.

## 2.1. Primijenjene tehnike i pokrivenost (Code Coverage)

| Tehnika testiranja | Primjenjiva? (Da/Ne) | Obrazloženje (ako nije primjenjiva) | Naziv unit test metoda u kodu |
|---|---|---|---|
| Statement coverage | Da | Svi izvršni iskazi su pokriveni; line coverage metode `Detalji` je 100% (80/80 linija). | `Detalji_NepostojeciOglas_VracaNotFound`, `Detalji_OglasSaPunimPodacima_MapiraVlasnikaLokacijuIKategorije`, `Detalji_PrijaveRazlicitihStatusa_RacunaStatistiku`, `Detalji_NeparanZbirPrihoda_ProsjecanPrihodZadrzavaDecimalu`, `Detalji_PrijavaSaStatusomVanTriKategorije_NeUvecavaBrojace` |
| Branch (Decision) coverage | Da | Svi ishodi svih odluka su pokriveni; branch coverage metode `Detalji` je 100% (66/66 grana, uključujući grane `?.` i `??` koje alat broji). | Svi `Detalji_*` testovi, posebno `Detalji_PrijavaSaStatusomVanTriKategorije_NeUvecavaBrojace` (default `switch`), `Detalji_OglasSaPunimPodacima_MapiraVlasnikaLokacijuIKategorije`, `Detalji_MajstorSaNepotpunomKategorijom_PostavljaNullKategoriju`, `Detalji_OglasBezListiPrijavaIUvjeta_VracaPrazneListe` |
| Condition coverage | Da | Dvije složene odluke: `JeVlasnik = A \|\| B` i `MozeApplicirati = A && B`; svaki uslov je bio true i false (tabela ispod). | `Detalji_KorisnikIUloga_OdredjujeDaLiJeVlasnik` (3 `DataRow` slučaja), `Detalji_UlogaKorisnika_OdredjujeMozeLiSePrijaviti` (3 `DataRow` slučaja) |
| MCDC coverage | Da | Za svaki uslov postoji par testova u kojem se mijenja samo taj uslov, a ishod odluke se mijenja (parovi ispod). | `Detalji_KorisnikIUloga_OdredjujeDaLiJeVlasnik`, `Detalji_UlogaKorisnika_OdredjujeMozeLiSePrijaviti` |
| Loop coverage | Da | `foreach` kroz `oglas.Prijave` testiran za 0, 1, 2 i m = 4 prolaza; petlja nema fiksan maksimum pa se `n−1`, `n`, `n+1` ne testiraju. | 0: `Detalji_BezPrijava_StatistikaImaPocetneVrijednosti`; 1: `Detalji_JednaPrihvacenaPrijava_BrojiPrihvacenu`; 2: `Detalji_DvijePrijaveSaDrugimStatusom_RacunaProsjek`; m = 4: `Detalji_PrijaveRazlicitihStatusa_RacunaStatistiku` |
| Data flow coverage | Da | All-uses za varijable koje prelaze granu ili petlju (DU tabela ispod). | `Detalji_OglasSaPrijavom_MapiraPodatkeMajstora`, `Detalji_JednaPrihvacenaPrijava_BrojiPrihvacenu`, `Detalji_DvijePrijaveSaDrugimStatusom_RacunaProsjek`, `Detalji_PrijaveRazlicitihStatusa_RacunaStatistiku`, `Detalji_BezPrijava_StatistikaImaPocetneVrijednosti`, `Detalji_OglasSaPunimPodacima_MapiraVlasnikaLokacijuIKategorije`, `Detalji_NeparanZbirPrihoda_ProsjecanPrihodZadrzavaDecimalu` |
| Path coverage | Da — bazni skup | Puna pokrivenost puteva nije moguća zbog `foreach` petlje (neograničen broj prolaza). Testiran je bazni skup od `V(G) = 11` linearno nezavisnih putanja iz sekcije 1 (tabela ispod). | P1: `Detalji_NepostojeciOglas_VracaNotFound`; P2: `Detalji_PrijaveNull_AnonimniKorisnik_SveZastaviceFalse`; P3: `Detalji_UlogaKorisnika_OdredjujeMozeLiSePrijaviti` (`k1`, `Klijent`); P4: `Detalji_JednaPrihvacenaPrijava_BrojiPrihvacenu`; P5: `Detalji_JednaPrijavaNaCekanju_BrojiNaCekanju`; P6: `Detalji_JednaOdbijenaPrijava_BrojiOdbijenu`; P7: `Detalji_PrijavaSaStatusomVanTriKategorije_NeUvecavaBrojace`; P8: `Detalji_DvijePrijaveSaDrugimStatusom_RacunaProsjek`; P9: `Detalji_OglasBezListiPrijavaIUvjeta_VracaPrazneListe`; P10: `Detalji_MajstorNijeVlasnik_PrijaveNull_MozeApplicirati`; P11: `Detalji_MajstorSePrijavio_OznacavaDaJeVecPrijavljen` |

### 2.1.1. Dokaz za tehnike koje coverage alat ne mjeri

#### Pokrivenost uslova i MC/DC

Odluka `JeVlasnik = (trenutniKorisnikId == VlasnikOglasaID) || User.IsInRole("Administrator")`
(`A = trenutniKorisnikId == VlasnikOglasaID`, `B = IsInRole("Administrator")`)

| Test (`Detalji_KorisnikIUloga_OdredjujeDaLiJeVlasnik`) | A | B | Ishod `JeVlasnik` | MC/DC par |
|---|---|---|---|---|
| `(VlasnikId, "Firma")` | T | F* | T | A: sa `(DrugiKorisnikId, "Firma")` |
| `("admin", "Administrator")` | F | T | T | B: sa `(DrugiKorisnikId, "Firma")` |
| `(DrugiKorisnikId, "Firma")` | F | F | F | — |

\* `B` se ne izvršava zbog kratkospojnog `||`; vrijednost je navedena kao logička vrijednost uslova.
Par za A: `(VlasnikId, "Firma")` → `(DrugiKorisnikId, "Firma")` mijenja samo A (T→F), ishod T→F.
Par za B: `("admin", "Administrator")` → `(DrugiKorisnikId, "Firma")` ima A = F u oba, mijenja B (T→F), ishod T→F.

Odluka `MozeApplicirati = User.IsInRole("Majstor") && trenutniKorisnikId != VlasnikOglasaID`
(`A = IsInRole("Majstor")`, `B = trenutniKorisnikId != VlasnikOglasaID`)

| Test (`Detalji_UlogaKorisnika_OdredjujeMozeLiSePrijaviti`) | A | B | Ishod `MozeApplicirati` | MC/DC par |
|---|---|---|---|---|
| `("m1", "Majstor")` | T | T | T | A: sa `("k1", "Klijent")`; B: sa `(VlasnikId, "Majstor")` |
| `(VlasnikId, "Majstor")` | T | F | F | B: sa `("m1", "Majstor")` |
| `("k1", "Klijent")` | F | T* | F | A: sa `("m1", "Majstor")` |

\* `B` se ne izvršava zbog kratkospojnog `&&`; vrijednost je navedena kao logička vrijednost uslova.
Par za A: `("m1", "Majstor")` → `("k1", "Klijent")` ima B = T u oba, mijenja A (T→F), ishod T→F.
Par za B: `("m1", "Majstor")` → `(VlasnikId, "Majstor")` ima A = T u oba, mijenja B (T→F), ishod T→F.

#### Pokrivenost petlji (`foreach` kroz `oglas.Prijave`)

| Prolazi | Test | Veličina `Prijave` |
|---|---|---|
| 0 | `Detalji_BezPrijava_StatistikaImaPocetneVrijednosti` | 0 (prazna lista) |
| 1 | `Detalji_JednaPrihvacenaPrijava_BrojiPrihvacenu` | 1 |
| 2 | `Detalji_DvijePrijaveSaDrugimStatusom_RacunaProsjek` | 2 |
| m = 4 | `Detalji_PrijaveRazlicitihStatusa_RacunaStatistiku` | 4 |

`oglas.Prijave == null` se obrađuje odlukom N6 prije ulaska u petlju (`Detalji_PrijaveNull_AnonimniKorisnik_SveZastaviceFalse`). `foreach` nema fiksan maksimum, pa `n−1`, `n` i `n+1` nisu primjenjivi.

#### Pokrivenost toka podataka (all-uses)

| Varijabla | Definicija (linija, čvor) | Upotreba (linija, čvor) | Def-clear putanja | Test |
|---|---|---|---|---|
| `oglas` | 301 (N2) | 302 p-use (N3) | N2 → N3, oba izlaza | `Detalji_NepostojeciOglas_VracaNotFound` (true), `Detalji_BezPrijava_StatistikaImaPocetneVrijednosti` (false) |
| `oglas` | 301 (N2) | 305, 313, 350, 352–353, 357–376 | N2 → N3(Ne) → N5 → N6/N13/N17 | `Detalji_BezPrijava_StatistikaImaPocetneVrijednosti`, `Detalji_OglasSaPunimPodacima_MapiraVlasnikaLokacijuIKategorije` |
| `trenutniKorisnikId` | 304 (N5) | 384 p-use (N18), 387 (N21), 388 (N24) | N5 → N17 → N18/N21/N24 | `Detalji_KorisnikIUloga_OdredjujeDaLiJeVlasnik`, `Detalji_UlogaKorisnika_OdredjujeMozeLiSePrijaviti`, `Detalji_MajstorSePrijavio_OznacavaDaJeVecPrijavljen` |
| `vlasnik` | 305 (N5) | 374 (N17) | N5 → N17; null i non-null grana `?.` | `Detalji_BezPrijava_StatistikaImaPocetneVrijednosti` (null), `Detalji_OglasSaPunimPodacima_MapiraVlasnikaLokacijuIKategorije` (non-null) |
| `brojPrihvacenih` | 307 (N5), 320 (`++`, N9) | 320 (`++` čita staru vrijednost), 352 (N17) | N5 → N17 (bez prihvaćene); N5 → N7 → N8 → N9 → N12 → N7 → N13 → N17 | `Detalji_BezPrijava_StatistikaImaPocetneVrijednosti`, `Detalji_JednaPrihvacenaPrijava_BrojiPrihvacenu`, `Detalji_VisePrihvacenihOdBrojaIzvrsilaca_PreostalaMjestaNisuNegativna` |
| `brojNaCekanju` | 308 (N5), 323 (`++`, N10) | 323, 379 (N17) | N5 → N17; N5 → N7 → N8 → N10 → N12 → N7 → N13 → N17 | `Detalji_BezPrijava_StatistikaImaPocetneVrijednosti`, `Detalji_JednaPrijavaNaCekanju_BrojiNaCekanju` |
| `brojOdbijenih` | 309 (N5), 326 (`++`, N11) | 326, 380 (N17) | N5 → N17; N5 → N7 → N8 → N11 → N12 → N7 → N13 → N17 | `Detalji_BezPrijava_StatistikaImaPocetneVrijednosti`, `Detalji_JednaOdbijenaPrijava_BrojiOdbijenu` |
| `zbirOcjena` | 310 (N5), 332 (N12) | 332 (`+=`), 351 (N15) | N5 → N7 → N8 → N12 (prvo sabiranje); N12 → N7 → N12 (akumulacija); N12 → N7 → N13 → N14 → N15 (prosjek) | `Detalji_OglasSaPrijavom_MapiraPodatkeMajstora`, `Detalji_DvijePrijaveSaDrugimStatusom_RacunaProsjek`, `Detalji_PrijaveRazlicitihStatusa_RacunaStatistiku` |
| `majstorUser` | 330 (N12) | 338 (N12) | N12 | `Detalji_OglasSaPrijavom_MapiraPodatkeMajstora` (non-null), `Detalji_PrijavaBezMajstora_KoristiZamjenskeVrijednosti` (null) |
| `prosjecnaOcjena` | 331 (N12) | 332, 342 (N12) | N12 | `Detalji_OglasSaPrijavom_MapiraPodatkeMajstora`, `Detalji_PrijavaBezMajstora_KoristiZamjenskeVrijednosti` |
| `prijaveDto` | 312 (N5) | 334 (N12), 377 (N17) | N5 → N17 (0 iteracija); N5 → N12 → N17 | `Detalji_BezPrijava_StatistikaImaPocetneVrijednosti`, `Detalji_PrijaveRazlicitihStatusa_RacunaStatistiku` |
| `brojPrijava` | 350 (N13) | 351 p-use (N14) | N13 → N14, oba izlaza | `Detalji_BezPrijava_StatistikaImaPocetneVrijednosti` (false), `Detalji_OglasSaPrijavom_MapiraPodatkeMajstora` (true) |
| `prosjecnaOcjenaPrijavljenih` | 351 (N14/N15/N16) | 381 (N17) | N14 → N15/N16 → N17 | `Detalji_BezPrijava_StatistikaImaPocetneVrijednosti`, `Detalji_PrijaveRazlicitihStatusa_RacunaStatistiku` |
| `preostalaMjesta` | 352 (N17) | 382 (N17) | N17 | `Detalji_JednaPrihvacenaPrijava_BrojiPrihvacenu`, `Detalji_VisePrihvacenihOdBrojaIzvrsilaca_PreostalaMjestaNisuNegativna` |
| `prosjecanPrihod` | 353 (N17) | 383 (N17) | N17 | `Detalji_NeparanZbirPrihoda_ProsjecanPrihodZadrzavaDecimalu` |

Neostvariv DU par: `zbirOcjena` (310 → 351). Do upotrebe na liniji 351 dolazi samo kada je `brojPrijava > 0`, što znači da je petlja barem jednom ušla i redefinisala `zbirOcjena` na liniji 332; kada je `brojPrijava == 0`, ternarni izraz ne izvršava granu sa `zbirOcjena`.

#### Pokrivenost puteva (bazni skup, `V(G) = 11`)

| Putanja | Sekvenca čvorova | Test |
|---|---|---|
| P1 | N1 → N2 → N3 → N4 → N28 | `Detalji_NepostojeciOglas_VracaNotFound` |
| P2 | N1 → N2 → N3 → N5 → N6 → N13 → N14 → N16 → N17 → N18 → N20 → N21 → N23 → N24 → N26 → N27 → N28 | `Detalji_PrijaveNull_AnonimniKorisnik_SveZastaviceFalse` |
| P3 | N1 → N2 → N3 → N5 → N6 → N7 → N13 → N14 → N16 → N17 → N18 → N20 → N21 → N23 → N24 → N26 → N27 → N28 | `Detalji_UlogaKorisnika_OdredjujeMozeLiSePrijaviti` (`k1`, `Klijent`) |
| P4 | N1 → N2 → N3 → N5 → N6 → N7 → N8 → N9 → N12 → N7 → N13 → N14 → N15 → N17 → N18 → N20 → N21 → N23 → N24 → N26 → N27 → N28 | `Detalji_JednaPrihvacenaPrijava_BrojiPrihvacenu` |
| P5 | N1 → N2 → N3 → N5 → N6 → N7 → N8 → N10 → N12 → N7 → N13 → N14 → N15 → N17 → N18 → N20 → N21 → N23 → N24 → N26 → N27 → N28 | `Detalji_JednaPrijavaNaCekanju_BrojiNaCekanju` |
| P6 | N1 → N2 → N3 → N5 → N6 → N7 → N8 → N11 → N12 → N7 → N13 → N14 → N15 → N17 → N18 → N20 → N21 → N23 → N24 → N26 → N27 → N28 | `Detalji_JednaOdbijenaPrijava_BrojiOdbijenu` |
| P7 | N1 → N2 → N3 → N5 → N6 → N7 → N8 → N12 → N7 → N13 → N14 → N15 → N17 → N18 → N20 → N21 → N23 → N24 → N26 → N27 → N28 | `Detalji_PrijavaSaStatusomVanTriKategorije_NeUvecavaBrojace` |
| P8 | N1 → N2 → N3 → N5 → N6 → N7 → N8 → N12 → N7 → N8 → N12 → N7 → N13 → N14 → N15 → N17 → N18 → N20 → N21 → N23 → N24 → N26 → N27 → N28 | `Detalji_DvijePrijaveSaDrugimStatusom_RacunaProsjek` |
| P9 | N1 → N2 → N3 → N5 → N6 → N13 → N14 → N16 → N17 → N18 → N19 → N21 → N23 → N24 → N26 → N27 → N28 | `Detalji_OglasBezListiPrijavaIUvjeta_VracaPrazneListe` |
| P10 | N1 → N2 → N3 → N5 → N6 → N13 → N14 → N16 → N17 → N18 → N20 → N21 → N22 → N24 → N26 → N27 → N28 | `Detalji_MajstorNijeVlasnik_PrijaveNull_MozeApplicirati` |
| P11 | N1 → N2 → N3 → N5 → N6 → N7 → N8 → N10 → N12 → N7 → N13 → N14 → N15 → N17 → N18 → N20 → N21 → N22 → N24 → N25 → N27 → N28 | `Detalji_MajstorSePrijavio_OznacavaDaJeVecPrijavljen` |

## 2.2. Dizajnirani testni slučajevi (Pregled)

| ID testa | Naziv unit test metode u kodu | Ulazni parametri | Očekivani izlaz / ponašanje | Koju granu / putanju pokriva (čvorovi sa CFG-a) |
|---|---|---|---|---|
| TC-01 | `Detalji_NepostojeciOglas_VracaNotFound` | `id = 99`, `DajOglasPoId` vraća `null` | `NotFoundResult` | N1 → N2 → N3 (Da) → N4 → N28; P1 |
| TC-02 | `Detalji_OglasSaUvjetimaIDozvolama_MapiraPodatkeOglasa` | Oglas 1 sa Uvjeti i VozackeDozvole | `ViewResult`, mapirani `Naslov`, `MaxPrihod`, `Uvjeti`, `VozackeDozvole` | N3 (Ne), N6, N7 (Ne, 0 prolaza), N13 → N28 |
| TC-03 | `Detalji_OglasSaPrijavom_MapiraPodatkeMajstora` | 1 prijava, majstor `m1` (ocjena 4.5, 3 recenzije) | `PrijavaDto` sa ispravnim ID, username, imenom i ocjenom | N7 (Da), N8 (NaCekanju → N10), N12, N7 (Ne); 1 prolaz |
| TC-04 | `Detalji_PrijavaBezMajstora_KoristiZamjenskeVrijednosti` | 1 prijava bez `Majstor` | `MajstorUsername = "m1"`, `MajstorIme = "—"`, ocjena 0 | N8, N12; grane `p.Majstor == null` |
| TC-05 | `Detalji_PrijaveRazlicitihStatusa_RacunaStatistiku` | 4 prijave: 2 prihvaćene (4.0, 5.0), 1 na čekanju (3.0), 1 odbijena (2.0); `BrojIzvrsilaca = 2` | Brojači 2/1/1, prosjek 3.5, `PreostalaMjesta = 0`, `ProsjecanPrihod = 1500` | N8 sve case grane, N12 ×4, N7 (Ne), N14 → N15; 4 prolaza |
| TC-06 | `Detalji_PrihvacenoManjeOdBrojaIzvrsilaca_RacunaPreostalaMjesta` | `BrojIzvrsilaca = 5`, 1 prihvaćena, 1 odbijena | `PreostalaMjesta = 4` | N8 (Prihvaceno, Odbijeno), 2 prolaza |
| TC-07 | `Detalji_VisePrihvacenihOdBrojaIzvrsilaca_PreostalaMjestaNisuNegativna` | `BrojIzvrsilaca = 1`, 2 prihvaćene | `PreostalaMjesta = 0` (clamp) | N9 ×2, N17; grana zasićenja |
| TC-08 | `Detalji_BezPrijava_StatistikaImaPocetneVrijednosti` | Prazna lista prijava, default oglas | Brojači 0, prosjek 0, `PreostalaMjesta = 2`, `ProsjecanPrihod = 1500` | N6 (Da), N7 (Ne, 0 prolaza), N14 → N16 |
| TC-09 | `Detalji_NeparanZbirPrihoda_ProsjecanPrihodZadrzavaDecimalu` | `MinPrihod = 1201`, `MaxPrihod = 1800` | `ProsjecanPrihod = 1500.5` | N17; decimalno dijeljenje |
| TC-10 | `Detalji_OglasBezListiPrijavaIUvjeta_VracaPrazneListe` | `Prijave = null`, `Uvjeti = null`, `VozackeDozvole = null` | Prazne liste u VM | N6 (Ne) → N13; P9 |
| TC-11 | `Detalji_OglasSaPunimPodacima_MapiraVlasnikaLokacijuIKategorije` | `Mjesto`, `VlasnikOglasa`, `Kategorije` (1 validna + 1 sa `Kategorija = null`), majstor sa slikom i kategorijom | `Lokacija`, `VlasnikUsername`, `VlasnikDisplayName`, `VlasnikSlika`, `Kategorije` bez praznih, `MajstorSlika`, `MajstorKategorija` | Neprazne grane `?.`/`??` na N12 i N17 |
| TC-12 | `Detalji_MajstorSaNepotpunomKategorijom_PostavljaNullKategoriju` | 3 prijave: majstor bez kategorija, kategorija `null`, naziv `null` | `MajstorKategorija = null` za sve | N12; sve null grane lanca `?.` |
| TC-13 | `Detalji_PrijavaSaStatusomVanTriKategorije_NeUvecavaBrojace` | 1 prijava status `Aktivan`, anonimni korisnik | Brojači 0/0/0, status mapiran, `PreostalaMjesta = 2` | N8 default grana; P7 |
| TC-14 | `Detalji_PrijaveNull_AnonimniKorisnik_SveZastaviceFalse` | `Prijave = null`, anonimni korisnik | Prazne prijave, `JeVlasnik`, `MozeApplicirati`, `VecApplicirao` = false | N6 (Ne) → N13, N18 (Ne), N21 (Ne), N24 (Ne); P2 |
| TC-15 | `Detalji_JednaPrihvacenaPrijava_BrojiPrihvacenu` | 1 prijava status `Prihvaceno`, anonimni korisnik | `BrojPrihvacenihPrijava = 1`, ostali 0 | N8 → N9 → N12 → N7 (Ne); P4 |
| TC-16 | `Detalji_JednaPrijavaNaCekanju_BrojiNaCekanju` | 1 prijava status `NaCekanju`, anonimni korisnik | `BrojNaCekanjuPrijava = 1`, ostali 0 | N8 → N10 → N12 → N7 (Ne); P5 |
| TC-17 | `Detalji_JednaOdbijenaPrijava_BrojiOdbijenu` | 1 prijava status `Odbijeno`, anonimni korisnik | `BrojOdbijenihPrijava = 1`, ostali 0 | N8 → N11 → N12 → N7 (Ne); P6 |
| TC-18 | `Detalji_DvijePrijaveSaDrugimStatusom_RacunaProsjek` | 2 prijave status `Aktivan` (ocjene 4 i 5), anonimni korisnik | Brojači 0, prosjek 4.5 | N8 default, N12 → N7 → N8 → N12, N14 → N15; P8 |
| TC-19 | `Detalji_MajstorNijeVlasnik_PrijaveNull_MozeApplicirati` | `Prijave = null`, prijavljen `m1`/`Majstor` | `MozeApplicirati = true`, `JeVlasnik = false`, `VecApplicirao = false` | N6 (Ne), N18 (Ne), N21 (Da) → N22, N24 (Ne); P10 |
| TC-20a | `Detalji_UlogaKorisnika_OdredjujeMozeLiSePrijaviti` | `("m1", "Majstor")` | `MozeApplicirati = true` | N21 → N22; MC/DC par za B |
| TC-20b | `Detalji_UlogaKorisnika_OdredjujeMozeLiSePrijaviti` | `(VlasnikId, "Majstor")` | `MozeApplicirati = false` | N21 → N23; MC/DC par za B |
| TC-20c | `Detalji_UlogaKorisnika_OdredjujeMozeLiSePrijaviti` | `("k1", "Klijent")` | `MozeApplicirati = false` | N21 → N23; P3; MC/DC par za A |
| TC-21 | `Detalji_MajstorSePrijavio_OznacavaDaJeVecPrijavljen` | 1 prijava `m1`, prijavljen `m1`/`Majstor` | `VecApplicirao = true` | N8 (NaCekanju → N10), N22, N24 → N25; P11 |
| TC-22a | `Detalji_KorisnikIUloga_OdredjujeDaLiJeVlasnik` | `(VlasnikId, "Firma")` | `JeVlasnik = true` | N18 → N19; MC/DC par za A |
| TC-22b | `Detalji_KorisnikIUloga_OdredjujeDaLiJeVlasnik` | `("admin", "Administrator")` | `JeVlasnik = true` | N18 → N20; MC/DC par za B |
| TC-22c | `Detalji_KorisnikIUloga_OdredjujeDaLiJeVlasnik` | `(DrugiKorisnikId, "Firma")` | `JeVlasnik = false` | N18 → N20; MC/DC par za A i B |

## 2.3. Dokaz izvršavanja i pokrivenosti

Screenshot Test Runner-a / Test Explorer-a (56 passed, svi `Detalji_*` testovi zeleni):

![Test Explorer – svi Detalji testovi prolaze](dodatak-izvjestaju/Nerina/slike/test-explorer-detalji.png)

Screenshot Code Coverage izvještaja (ReportGenerator, klasa `OglasRadnoMjestoController`, red `Detalji()`: 100% linije / 100% grane, 66/66 grana):

![Code coverage izvještaj za metodu Detalji](dodatak-izvjestaju/Nerina/slike/coverage-detalji.png)

Napomena: coverage alat mjeri pokrivenost linija i grana. Pokrivenost uslova, MC/DC, petlji, toka podataka i puteva dokazana je tabelama u 2.1.1 i 2.2. Za ponovno generisanje izvještaja pokrenuti `src/Popravka.ba/PopravkaBa.Tests/pokrivenost.cmd`.

---

# 3. Code Tuning (Optimizacija performansi)

**Alat korišten za mjerenje:** `Stopwatch` + `GC.GetTotalAllocatedBytes(precise: true)`, konfiguracija Release, 5 serija × 1000 poziva po seriji, 200 prijava i 32 kategorije, warm-up 200 poziva; u izvještaj ide medijan 5 serija. Detaljan ispis je u [performanse-tuning.txt](dodatak-izvjestaju/Nerina/performanse-tuning.txt).

## 3.1. Pregled primijenjenih tehnika i rezultata mjerenja

| Faza / Tehnika tuninga | Git Commit Hash | Opis izmjene (1 rečenica) | Vrijeme izvršavanja (µs) | Alocirana memorija (B) | McCabe (V(G)) | Indeks održavanja (MI) |
| :--- | :---: | :--- | :---: | :---: | :---: | :---: |
| **0. Baseline (prije tuninga)** | `3ab43a4d1c4ed30bfe38dc6147b8eed0f2ce45c9` | Početno stanje metode `Detalji`. | 72,996 | 36 888 | 41 | 38 |
| **1. Jamming (spajanje petlji)** | `ea7ca10f702c0852f42a0e75aceb316bdcb75324` | `Detalji2`: `VecApplicirao` se računa unutar postojeće `foreach` petlje, a drugi prolaz `Any` je uklonjen. | 70,213 | 36 732 | 40 | 38 |
| **2. Eliminacija zajedničkih podizraza i LINQ međukoraka** | `c5c738bf59de77a916f0c226079f7a8c0d497ca1` | `Detalji3`: lokalni `majstor`, `majstorId`, `statusPrijave` i ručna jednoprolazna izgradnja `Kategorije` bez `Select`/`Where`. | 66,131 | 36 644 | 41 | 36 |
| **3. Unaprijed izračunat kapacitet / minimizacija alokacija** | `2a42fdd55c35daa41f523de57222e58f25f5b2de` | `Detalji4`: `prijaveDto` i `kategorije` se alociraju sa poznatim kapacitetom. | 61,016 | 33 740 | 45 | 35 |

Screenshot Code Metrics za sve verzije:

![Code Metrics za sve verzije metode Detalji](dodatak-izvjestaju/Nerina/slike/code-metrics-tuning.png)

## 3.2. Diskusija (Performanse vs. Kvalitet koda)

**Git commit hash sa implementiranim promjenama:** `2a42fdd55c35daa41f523de57222e58f25f5b2de`

**Kratka analiza (maksimalno 4 rečenice):** Jamming je uklonio drugi prolaz kroz listu prijava i closure `Any`, pa je vrijeme palo sa 73,0 na 70,2 µs, a memorija sa 36 888 na 36 732 B po pozivu. Eliminacija zajedničkih podizraza i LINQ međukoraka dodatno je smanjila vrijeme na 66,1 µs i memoriju na 36 644 B po pozivu, dok je preallokacija kapaciteta lista najviše uticala na memoriju (33 740 B po pozivu) i vrijeme na 61,0 µs. McCabe V(G) je 40 za `Detalji2`, 41 za `Detalji3` i 45 za `Detalji4` (baseline 41), dok je MI ostao 38 kod `Detalji2`, a zatim pao na 36 i 35, jer su dodatni uslovi, lokalne varijable i ručne petlje povećali broj odluka i linija. Ukupno je vrijeme izvršavanja smanjeno oko 16% i alokacije oko 8,5%, ali je metoda duža i složenija za održavanje od baseline verzije.

---

# 4. Refaktoring

**Finalni Git commit hash (nakon refaktoringa):** `01ad17430038db273bbc12fbe4d4cf68991f5d2e`

**Polazna tačka:** `Detalji4` iz faze 3 (commit `2a42fdd55c35daa41f523de57222e58f25f5b2de`). Metoda je refaktorisana na mjestu, bez promjene ponašanja; svi testovi prolaze.

## 4.1. Pregled refaktoring koraka po checklisti

| Redni br. | Naziv refaktoring tehnike | Stavka iz checkliste (Predavanje 8-1) | Kratki opis promjene u kodu |
|---:|---|---|---|
| 1 | Rename a variable with a clearer or more informative name | Stavka 2 – Rename a variable with a clearer or more informative name | U `ObradiPrijaveAsync` petlja koristi `prijava` umjesto `p`; u `NapraviKategorije` `kategorija` umjesto `k`. |
| 2 | Move a complex boolean expression into a well-named boolean function | Stavka 15 – Move a complex boolean expression into a well-named boolean function | `JeVlasnik` i `MozeApplicirati` izrazi izdvojeni su u `JeVlasnikOglasa(...)` i `MozeAppliciratiNaOglas(...)`. |
| 3 | Extract a routine | Stavka 21 – Extract a routine | `Detalji4` sada samo orkestrira; izdvojene su `ObradiPrijaveAsync(...)`, `NapraviKategorije(...)` i `NapraviViewModel(...)`. |
| 4 | Pass a whole object rather than specific fields | Stavka 30 – Pass a whole object rather than specific fields | `ObradiPrijaveAsync` vraća `ObradaPrijava` (`readonly record struct`) umjesto `out` parametara, a `NapraviViewModel` prima `oglas`, `vlasnik` i `ObradaPrijava` kao cjeline. |
| 5 | Hide routines that are not intended to be used outside the class | Stavka 50 – Hide routines that are not intended to be used outside the class | Sve nove pomoćne metode su `private`. |

## 4.2. Poređenje metrika (Poslije tuninga vs. Poslije refaktoringa)

| Metrika (Code Metrics) | Poslije Code Tuninga (Faza 3) | Poslije Refaktoringa (Faza 4) | Promjena (Δ) |
|---|---:|---:|---:|
| Ciklomatska kompleksnost (V(G)) | 45 | 2 | -43 |
| Broj linija koda (LOC) | 35 | 9 | -26 |
| Indeks održavanja (MI) | 35 | 62 | +27 |
| Class Coupling | 33 | 15 | -18 |

Metrike pomoćnih metoda nakon refaktoringa:

| Metoda | V(G) | LOC (Executable) | MI | Class Coupling |
|---|---:|---:|---:|---:|
| `ObradiPrijaveAsync` | 25 | 20 | 47 | 18 |
| `NapraviKategorije` | 8 | 6 | 68 | 6 |
| `NapraviViewModel` | 11 | 3 | 66 | 20 |
| `JeVlasnikOglasa` | 2 | 1 | 89 | 2 |
| `MozeAppliciratiNaOglas` | 2 | 1 | 89 | 2 |

Screenshot finalnog stanja Code Metrics alata:

![Code Metrics poslije refaktoringa](dodatak-izvjestaju/Nerina/slike/code-metrics-refaktoring.png)

## 4.3. Zaključak o refaktoringu

**Kratka analiza (maksimalno 3 rečenice):** Refaktoring je smanjio ciklomatsku kompleksnost glavne metode `Detalji4` sa 45 na 2 i broj izvršnih linija sa 35 na 9, dok je indeks održavanja porastao sa 35 na 62, a Class Coupling sa 33 na 15. Složenost je preraspoređena na pomoćne metode — najzahtjevnija je `ObradiPrijaveAsync` (V(G) = 25, MI = 47), dok su `NapraviViewModel` (V(G) = 11), `NapraviKategorije` (V(G) = 8) i dvije boolean pomoćne metode (V(G) = 2) znatno jednostavnije i lakše za testiranje. Ponašanje metode je očuvano, što potvrđuje 1360 testova (uključujući provjeru svih verzija), pa refaktoring predstavlja neto dobitak u održivosti u odnosu na tuning verziju.

