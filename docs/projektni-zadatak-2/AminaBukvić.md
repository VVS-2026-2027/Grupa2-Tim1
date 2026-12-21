# Izvještaj – Projektni zadatak II (Verifikacija i validacija softvera)

* **Ime i prezime studenta:** Amina Bukvić
* **Broj indeksa:** 20049
* **Tim / Grupa:** Grupa2-Tim1
* **Analizirana metoda:** `PrijavaOglasService.PrihvatiPonudu()`


> **Napomena za studente:** Popunjavajte isključivo polja označena u uglastim zagradama `[...]`. Držite se ograničenja broja rečenica - duži generički tekstovi se neće čitati niti bodovati. Svi dokazi (slike, logovi) moraju biti commitovani u repozitorij u folderu `/dodatak_izvjestaju/ime_studenta`.

---

## 0. Proširenje metode

Originalna metoda imala je ciklomatsku kompleksnost 6 (Code Metrics), samo jedan `if`, jednu petlju i `Count(...)` kao jedino računanje, pa je proširena prije početka rada:

* **Provjere na početku (bacaju `InvalidOperationException`):** prijava je već prihvaćena ili odbijena, oglas nije aktivan, `BrojIzvrsilaca ≤ 0`. Time se sprječava dvostruko prihvatanje iste prijave i prihvatanje na zatvorenom ili neispravnom oglasu.
* **Ručna petlja umjesto `Count(...)`:** jedna `foreach` petlja broji prihvaćene prijave i prijave na čekanju.
* **Preračunavanje:** preostala mjesta = `BrojIzvrsilaca − prihvaćene` (ne manje od 0); višak = prijave na čekanju − preostala mjesta. Ako višak postoji, odbija se toliko najkasnijih prijava po `VrijemePrijave`, a oglas se zatvara kada preostalih mjesta nema.

Ponašanje za postojeće slučajeve je zadržano (popunjen oglas i dalje odbija sve prijave na čekanju i postaje neaktivan), pa postojeći testovi iz prethodnog zadatka prolaze bez izmjene.

## 1. McCabe metrika i kontrolni graf

**Početni Git commit hash (baseline):** `b25c047`

### 1.1. Poređenje ručnog proračuna i IDE alata

| Metrika | Ručni proračun | Rezultat IDE alata (Code Metrics) | Napomena / Razlika |
| :--- | :---: | :---: | :--- |
| **Ciklomatska kompleksnost ($V(G)$)** | 13 | 13 | Identično: Code Metrics broji iste odluke kao graf (8 `if`/`else if`, 2 `foreach` i 2 operatora `??` koji bacaju izuzetak), a lambde u `Where` i `OrderByDescending` nemaju grananja, pa ne dodaju složenost. |
| **Broj linija koda (LOC)** | - | 28 | Lines of Executable Code (Lines of Source Code: 67) |
| **Indeks održavanja (MI)** | - | 46 | - |
| **Dubina nasljeđivanja / Coupling** | - | 1 / 16 | Dubina nasljeđivanja se odnosi na klasu `PrijavaOglasService` |

Ručno: N = 26 čvorova (uključujući Kraj), E = 37 ivica, V(G) = 37 − 26 + 2 = 13. Provjera: 12 odluka (čvorovi 1, 3, 5, 7, 9, 12, 13, 15, 17, 19, 21, 23) + 1 = 13. Operator `?? throw` u čvorovima 1 i 5 je crtan kao odluka jer stvarno mijenja tok: za `null` metoda se prekida izuzetkom.

### 1.2. Kontrolni graf i IDE Code Metrics

* **Rukom nacrtan kontrolni graf (CFG):**
  ![CFG](./dodatak-izvjestaju/Amina_Bukvic/cfg.png)

| Čvor | Kod |
| :--: | :--- |
| 1 | `var prijava = await _prijavaRepo.DajPoIdAsync(prijavaId) ??` (da li je `prijava` null?) |
| 2 | `throw new KeyNotFoundException(...)` |
| 3 | `if (prijava.StatusPrijave != Status.NaCekanju)` |
| 4 | `throw new InvalidOperationException("Prijava je već obrađena.")` |
| 5 | `var oglas = await _oglasRepo.DajPoIdAsync(prijava.OglasID) ??` (da li je `oglas` null?) |
| 6 | `throw new KeyNotFoundException(...)` |
| 7 | `if (oglas.StatusOglasa != Status.Aktivan)` |
| 8 | `throw new InvalidOperationException("Oglas više nije aktivan.")` |
| 9 | `if (oglas.BrojIzvrsilaca <= 0)` |
| 10 | `throw new InvalidOperationException("Oglas nema ispravan broj izvršilaca.")` |
| 11 | `prijava.StatusPrijave = Status.Prihvaceno; await UrediAsync(prijava); var svePrijave = ...; int prihvacene = 0; int brojNaCekanju = 0;` |
| 12 | `foreach (var p in svePrijave)` |
| 13 | `if (p.StatusPrijave == Status.Prihvaceno)` |
| 14 | `prihvacene++` |
| 15 | `else if (p.StatusPrijave == Status.NaCekanju)` |
| 16 | `brojNaCekanju++` |
| 17 | `int preostalaMjesta = oglas.BrojIzvrsilaca - prihvacene; if (preostalaMjesta < 0)` |
| 18 | `preostalaMjesta = 0` |
| 19 | `int visak = brojNaCekanju - preostalaMjesta; if (visak > 0)` |
| 20 | `var zaOdbijanje = svePrijave.Where(...).OrderByDescending(...).Take(visak).ToList();` |
| 21 | `foreach (var p in zaOdbijanje)` |
| 22 | `p.StatusPrijave = Status.Odbijeno; await UrediAsync(p);` |
| 23 | `if (preostalaMjesta == 0)` |
| 24 | `oglas.StatusOglasa = Status.Neaktivan; await UrediAsync(oglas); return true;` |
| 25 | `return false;` |
| 26 | Kraj metode |

* **Screenshot IDE Code Metrics alata:**
  ![Code Metrics](./dodatak-izvjestaju/Amina_Bukvic/code-metrics-baseline.png)
* **Raspisane putanje u kontrolnom grafu** (`[...]×n` znači n prolaza kroz petlju tom granom; "odabrana" je prijava koja se prihvata):

| # | Putanja | Nova pokrivena ivica | Ulaz koji je izaziva |
| :-- | :--- | :--- | :--- |
| P1 | 1→3→5→7→9→11→[12→13→14]→12→17→19→23→25→26 | osnovna | `BrojIzvrsilaca = 2`, prijave: [odabrana] |
| P2 | 1→2→26 | 1→2, 2→26 | Nepostojeća prijava |
| P3 | 1→3→4→26 | 3→4, 4→26 | Prijava je već prihvaćena ili odbijena |
| P4 | 1→3→5→6→26 | 5→6, 6→26 | Nepostojeći oglas |
| P5 | 1→3→5→7→8→26 | 7→8, 8→26 | Oglas je neaktivan |
| P6 | 1→3→5→7→9→10→26 | 9→10, 10→26 | `BrojIzvrsilaca = 0` |
| P7 | 1→3→5→7→9→11→12→17→19→23→25→26 | odluka 12 = F bez ijednog prolaza | `BrojIzvrsilaca = 1`, prazna lista prijava |
| P8 | 1→3→5→7→9→11→[12→13→15]→12→17→19→23→25→26 | 13→15, 15→12 | `BrojIzvrsilaca = 2`, prijave: [odbijena] |
| P9 | 1→3→5→7→9→11→[12→13→15→16]→12→17→19→23→25→26 | 15→16, 16→12 | `BrojIzvrsilaca = 2`, prijave: [druga na čekanju] |
| P10 | 1→3→5→7→9→11→[12→13→14]→12→17→19→23→24→26 | 23→24, 24→26 | `BrojIzvrsilaca = 1`, prijave: [odabrana] |
| P11 | 1→3→5→7→9→11→[12→13→14]×2→12→17→18→19→23→24→26 | 17→18, 18→19 | `BrojIzvrsilaca = 1`, prijave: [odabrana, ranije prihvaćena] |
| P12 | 1→3→5→7→9→11→[12→13→14]→[12→13→15→16]×2→12→17→19→20→[21→22]→21→23→25→26 | 19→20, 20→21, 21→22, 22→21, 21→23 | `BrojIzvrsilaca = 2`, prijave: [odabrana, ranija na čekanju, kasnija na čekanju] |
| P13 | 1→3→5→7→9→11→…→19→20→21→23→… | odluka 21 = F bez ijednog prolaza | Neizvodljiva |

P13 nije izvodljiva: kada je `visak > 0`, na čekanju postoji barem jedna prijava, pa lista `zaOdbijanje` nikad nije prazna i petlja u čvoru 21 se uvijek izvrši barem jednom. Zato bazni skup ima 12 izvodljivih putanja.

### 1.3. Diskusija kvaliteta koda

**Kratka analiza (maksimalno 3 rečenice):** V(G) = 13 je iznad preporučene granice od 10, pa bazni skup traži 13 putanja (12 izvodljivih) i metoda je primjetno teža za testiranje od ostalih metoda klase (CC 1–6). MI 46 je još u zelenoj zoni Visual Studio skale, ali je najniži u klasi, jer je metoda duga (28 izvršnih linija) i ima mnogo operatora i operanada. Složenost dolazi iz niza ranih provjera na početku i grananja u petlji brojanja, što su prirodni kandidati za izdvajanje u pomoćne metode pri refaktoringu.

---

## 2. White-box testiranje

**Git commit hash sa implementiranim testovima:** `777f977`

Testovi su u `PopravkaBa.Tests/PrijaveOglasRadnoMjesto/PrijavaOglasServiceTests.cs`, u sekciji `PrihvatiPonudu (white-box)`. Iznad svakog testa u komentaru su navedene tehnika i slučaj koji pokriva. Pet testova iz prethodnog zadatka (TC-01, TC-03, TC-13, TC-14, TC-15) zadržano je i dopunjeno komentarima.

### 2.1. Primijenjene tehnike i pokrivenost (Code Coverage)

| Tehnika testiranja | Primjenjiva? (Da/Ne) | Obrazloženje (ako nije primjenjiva) | Naziv unit test metoda u kodu |
| :--- | :---: | :--- | :--- |
| **Statement coverage** | Da | / | `TC-01–TC-06, TC-10, TC-11, TC-12` |
| **Branch (Decision) coverage** | Da | / | `TC-01–TC-12` (obje grane svih 12 odluka) |
| **Condition coverage** | Ne | Metoda nema složenih uslova: svaka od 12 odluka ima jedan uslov, bez `&&` i `\|\|`, pa se condition coverage svodi na branch coverage. | / |
| **MCDC coverage** | Ne | Iz istog razloga: nema odluke sa više uslova čiji bi se nezavisni uticaj dokazivao parovima testova. | / |
| **Loop coverage** | Da | Petlja brojanja: 0, 1, 2 i m = 10 prolaza. Petlja odbijanja: 1, 2 i m = 5 prolaza; 0 prolaza nije izvodljivo (P13). Petlje nemaju fiksan maksimum, pa se n − 1, n i n + 1 ne testiraju. | `TC-07 (0), TC-06 (1), TC-11 (2), TC-17 (m)`; `TC-12 (1), TC-16 (2), TC-17 (m)` |
| **Data flow coverage** | Da | All-uses za `prihvacene`, `brojNaCekanju`, `preostalaMjesta` i `visak` (tabela ispod) | `TC-06, TC-07, TC-09, TC-10, TC-11, TC-12, TC-17` |
| **Path coverage** | Da (bazni skup) | Puna pokrivenost puteva nije moguća jer dvije `foreach` petlje daju neograničen broj puteva. Testiran je basis path coverage: V(G) = 13 linearno nezavisnih putanja iz sekcije 1, od kojih je 12 izvodljivo. | `TC-01–TC-12` |

**Data flow (all-uses):**

| Varijabla | DU par (def → upotreba) | Test |
| :--- | :--- | :--- |
| `prihvacene` | 11 (= 0) → c-use 17, bez prolaza kroz čvor 14 | TC-07 |
| `prihvacene` | 14 → c-use 17 | TC-06 |
| `prihvacene` | 14 → c-use 14 (sljedeći prolaz) | TC-11 |
| `brojNaCekanju` | 11 (= 0) → c-use 19 | TC-06 |
| `brojNaCekanju` | 16 → c-use 19 | TC-09 |
| `brojNaCekanju` | 16 → c-use 16 (sljedeći prolaz) | TC-12 |
| `preostalaMjesta` | 17 → p-use 17 (true / false) | TC-11 / TC-06 |
| `preostalaMjesta` | 17 → c-use 19, p-use 23 (false / true) | TC-06 / TC-10 |
| `preostalaMjesta` | 18 → c-use 19, p-use 23 | TC-11 |
| `visak` | 19 → p-use 19 (true / false) | TC-12 / TC-09 |
| `visak` | 19 → c-use 20 (`Take(visak)`) | TC-12, TC-17 |

### 2.2. Dizajnirani testni slučajevi (Pregled)

| ID testa | Naziv unit test metode u kodu | Ulazni parametri | Očekivani izlaz / ponašanje | Koju granu / putanju pokriva (čvorovi sa CFG-a) |
| :--- | :--- | :--- | :--- | :--- |
| **TC-01** | `PrihvatiPonudu_NepostojecaPrijava_BacaKeyNotFoundException` | prijava ne postoji | `KeyNotFoundException`, oglas se ne dohvata | P2: 1→2→26 |
| **TC-02** | `PrihvatiPonudu_PrijavaVecObradjena_BacaInvalidOperationException` | status prijave `Prihvaceno` / `Odbijeno` | `InvalidOperationException`, status se ne mijenja | P3: 1→3→4→26 |
| **TC-03** | `PrihvatiPonudu_NepostojeciOglas_BacaKeyNotFoundException` | oglas ne postoji | `KeyNotFoundException`, ništa se ne sprema | P4: 1→3→5→6→26 |
| **TC-04** | `PrihvatiPonudu_NeaktivanOglas_BacaInvalidOperationException` | oglas `Neaktivan` | `InvalidOperationException`, prijava ostaje na čekanju | P5: 1→3→5→7→8→26 |
| **TC-05** | `PrihvatiPonudu_NeispravanBrojIzvrsilaca_BacaInvalidOperationException` | `BrojIzvrsilaca` = 0 / −1 | `InvalidOperationException` | P6: 1→3→5→7→9→10→26 |
| **TC-06** | `PrihvatiPonudu_SamoOdabranaIDvaMjesta_OglasOstajeAktivan` | 2 mjesta, prijave: [odabrana] | `false`, prijava prihvaćena, oglas aktivan | P1: 1→3→5→7→9→11→[12→13→14]→12→17→19→23→25→26 |
| **TC-07** | `PrihvatiPonudu_PraznaListaPrijava_OglasOstajeAktivan` | 1 mjesto, prijave: [] | `false`, oglas aktivan | P7: 1→3→5→7→9→11→12→17→19→23→25→26 |
| **TC-08** | `PrihvatiPonudu_OdbijenaPrijavaUListi_NeBrojiSeINeMijenja` | 2 mjesta, prijave: [odbijena] | `false`, odbijena se ne mijenja | P8: …→11→[12→13→15]→12→17→19→23→25→26 |
| **TC-09** | `PrihvatiPonudu_NaCekanjuManjeNegoMjesta_NikogNeOdbija` | 2 mjesta, prijave: [na čekanju] | `false`, prijava ostaje na čekanju | P9: …→11→[12→13→15→16]→12→17→19→23→25→26 |
| **TC-10** | `PrihvatiPonudu_ZadnjeSlobodnoMjesto_ZatvaraOglas` | 1 mjesto, prijave: [odabrana] | `true`, oglas `Neaktivan` | P10: …→11→[12→13→14]→12→17→19→23→24→26 |
| **TC-11** | `PrihvatiPonudu_VisePrihvacenihNegoMjesta_PreostalaMjestaNisuNegativna` | 1 mjesto, prijave: [odabrana, ranije prihvaćena] | `true`, oglas `Neaktivan` | P11: …→11→[12→13→14]×2→12→17→18→19→23→24→26 |
| **TC-12** | `PrihvatiPonudu_ViseNaCekanjuNegoMjesta_OdbijaNajkasnijuPrijavu` | 2 mjesta, prijave: [odabrana, ranija i kasnija na čekanju] | `false`, kasnija odbijena, ranija čeka | P12: …→11→[12→13→14]→[12→13→15→16]×2→12→17→19→20→[21→22]→21→23→25→26 |
| **TC-13** | `PrihvatiPonudu_ImaSlobodnihMjesta_OstavljaOglasAktivnim` | 2 mjesta, prijave: [odabrana, na čekanju] | `false`, druga prijava ostaje na čekanju | Loop: 2 prolaza (13 = T i F); odluka 19 = F |
| **TC-14** | `PrihvatiPonudu_PopunjenOglas_OdbijaPrijaveNaCekanju` | 2 mjesta, prijave: [odabrana, ranije prihvaćena, na čekanju] | prijava na čekanju odbijena | Branch: 19 = T i 23 = T u istom pozivu; loop: 3 prolaza |
| **TC-15** | `PrihvatiPonudu_PopunjenOglas_ZatvaraOglas` | 2 mjesta, prijave: [odabrana, ranije prihvaćena] | `true`, oglas `Neaktivan` | Branch: 23 = T bez viška |
| **TC-16** | `PrihvatiPonudu_ZadnjeMjestoIDvijeNaCekanju_OdbijaObje` | 1 mjesto, prijave: [odabrana, 2 na čekanju] | `true`, obje odbijene | Loop: petlja odbijanja 2 prolaza |
| **TC-17** | `PrihvatiPonudu_DevetNaCekanjuICetiriMjesta_OdbijaPetNajkasnijih` | 5 mjesta, prijave: [odabrana, 9 na čekanju] | `false`, 5 najkasnijih odbijeno, 4 čekaju | Loop: m prolaza (10 i 5); data flow `visak` → `Take(visak)` |

### 2.3. Dokaz izvršavanja i pokrivenosti

**Screenshot Test Runner-a i Code Coverage alata:**
![Testovi](./dodatak-izvjestaju/Amina_Bukvic/testovi-passed.png)
![Pokrivenost](./dodatak-izvjestaju/Amina_Bukvic/pokrivenost.png)
![Pokrivenost koda](./dodatak-izvjestaju/Amina_Bukvic/pokrivenost-kod.png)
![Pokrivenost koda 2](./dodatak-izvjestaju/Amina_Bukvic/pokrivenost-kod-2.png)

Svih 1356 testova prolazi, a `PrihvatiPonudu` ima 100% pokrivenost linija i grana. Coverage alat prikazuje CC 24 umjesto 13 jer broji grane u kompajliranom kodu, gdje async state machine dodaje grane za svaki `await`; Crap Score jednak CC potvrđuje potpunu pokrivenost.

---

## 3. Code Tuning (Optimizacija performansi)

**Alat korišten za mjerenje:** `Stopwatch i GC.GetTotalAllocatedBytes, 5 serija po 100.000 poziva, medijan, Release; oglas sa 100 prijava (metoda odbija 20)`

### 3.1. Pregled primijenjenih tehnika i rezultata mjerenja

| Faza / Tehnika tuninga | Git Commit Hash | Opis izmjene (1 rečenica) | Vrijeme izvršavanja ($\mu s$) | Alocirana memorija (B) | McCabe ($V(G)$) | Indeks održavanja (MI) |
| :--- | :---: | :--- | :---: | :---: | :---: | :---: |
| **0. Baseline (prije tuninga)** | `b25c047` | Početno stanje metode | `1,976` | `3344` | `13` | `46` |
| **1. Jamming (spajanje petlji)** | `634499d` | `PrihvatiPonudu2: prijave na čekanju se skupljaju u petlji brojanja, pa nestaje drugi prolaz (Where) kroz sve prijave.` | `1,830` | `4456` | `13` | `46` |
| **2. Uređivanje testova po frekvenciji** | `8fee5e2` | `PrihvatiPonudu3: status NaCekanju, najčešći na otvorenom oglasu, provjerava se prije statusa Prihvaceno.` | `1,856` | `4456` | `13` | `46` |
| **3. Eliminacija zajedničkih podizraza** | `938ddbd` | `PrihvatiPonudu4: p.StatusPrijave se u petlji čita jednom i čuva u lokalnoj varijabli.` | `1,887` | `4456` | `13` | `46` |

Vrijeme je medijan četiri pokretanja mjernog testa sa zatvorenim ostalim programima (svako pokretanje je medijan od 5 serija po 100.000 poziva). Dva ranija pokretanja, sa otvorenim Visual Studijem i browserom, odbačena su jer su se rezultati razlikovali i do 30 %.

| Verzija | A (µs) | B (µs) | C (µs) | D (µs) | Medijan (µs) | Memorija (B) |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: |
| `PrihvatiPonudu` | 1,960 | 2,042 | 1,745 | 1,992 | **1,976** | 3344 |
| `PrihvatiPonudu2` | 1,670 | 1,933 | 1,727 | 1,950 | **1,830** | 4456 |
| `PrihvatiPonudu3` | 1,695 | 2,011 | 1,701 | 2,087 | **1,856** | 4456 |
| `PrihvatiPonudu4` | 1,772 | 2,001 | 1,559 | 2,099 | **1,887** | 4456 |

Puni ispis mjerenja: [mjerenje.txt](./dodatak-izvjestaju/Amina_Bukvic/mjerenje.txt)

Mjerni test je `PrijavaOglasServicePerformanceTests.PrihvatiPonudu_SveVerzije_Mjerenje` (commit `7327ecd`). Repozitoriji su zamijenjeni ručnim lažnim klasama umjesto Moq-a, da se mjeri kod metode, a ne mock biblioteka. Metoda mijenja statuse prijava, pa se prije svakog poziva vraća početno stanje; taj trošak je isti za sve verzije.

McCabe i MI su očitani iz Code Metrics alata za svaku verziju:

![Code Metrics tuning](./dodatak-izvjestaju/Amina_Bukvic/code-metrics-tuning.png)

Sve četiri verzije prolaze istih 19 white-box test slučajeva (76 izvršavanja), što pokazuje da tuning nije promijenio ponašanje metode:

![Testovi nad svim verzijama](./dodatak-izvjestaju/Amina_Bukvic/testovi-verzije.png)

### 3.2. Diskusija (Performanse vs. Kvalitet koda)

**Git commit hash sa implementiranim promjenama:** `938ddbd`

**Kratka analiza (maksimalno 4 rečenice):** Jamming je jedina tehnika sa mjerljivim efektom: PrihvatiPonudu2 je brža za oko 7 % (1,976 → 1,830 µs) jer se 100 prijava prolazi jednom umjesto dva puta, ali alocira 33 % više memorije (3344 → 4456 B), jer nova lista `naCekanju` raste dok se puni, a `OrderByDescending` je zatim još jednom kopira. Uređivanje testova po frekvenciji i eliminacija zajedničkih podizraza nisu donijeli mjerljivo ubrzanje, jer su razlike od 1–3 % manje od variranja između pokretanja (npr. PrihvatiPonudu4 od 1,559 do 2,099 µs), a JIT kompajler čitanje svojstva u petlji vjerovatno već sam optimizuje. McCabe je u svim verzijama ostao 13, jer nijedna tehnika nije dodala ni uklonila odluku (petlje, `if` i `else if` su samo premještani ili spojeni). MI je ostao 46, jer se broj izvršnih linija promijenio najviše za jednu (28 → 27 → 27 → 28), pa tuning nije pogoršao održivost koda.

---

## 4. Refaktoring

**Finalni Git commit hash (nakon refaktoringa):** `43e1c1d`

Refaktorisana je posljednja tuning verzija, `PrihvatiPonudu4`. Tuning tehnike su zadržane: jedan prolaz kroz prijave (jamming), provjera statusa `NaCekanju` prva i status pročitan jednom u lokalnu varijablu, samo su premješteni u pomoćnu metodu `RazvrstajPrijave`.

### 4.1. Pregled refaktoring koraka po checklisti

| Redni br. | Naziv refaktoring tehnike | Stavka iz checkliste (Predavanje 8-1) | Kratki opis promjene u kodu |
| :---: | :--- | :--- | :--- |
| **1.** | `Extract Method` | `Stavka 21 – Extract a routine` | `Dohvatanje prijave i provjere da postoji i da je na čekanju izdvojeni su u DajPrijavuNaCekanju.` |
| **2.** | `Extract Method` | `Stavka 21 – Extract a routine` | `Dohvatanje oglasa i provjere da postoji, da je aktivan i da ima ispravan broj izvršilaca izdvojeni su u DajOglasZaPrihvatanje.` |
| **3.** | `Extract Method` | `Stavka 21 – Extract a routine` | `Petlja koja broji prihvaćene i skuplja prijave na čekanju izdvojena je u RazvrstajPrijave, koja vraća oba rezultata kao tuple.` |
| **4.** | `Extract Method` | `Stavka 21 – Extract a routine` | `Sortiranje i petlja odbijanja najkasnijih prijava izdvojeni su u OdbijNajkasnijePrijave.` |
| **5.** | `Rani izlaz iz metode` | `Stavka 18 – Return as soon as you know the answer instead of assigning a return value within nested if-then-else statements` | `OdbijNajkasnijePrijave odmah izlazi kada nema viška (if (brojZaOdbijanje <= 0) return;), umjesto da je cijelo odbijanje ugniježđeno u if (visak > 0).` |
| **6.** | `Zamjena izraza metodom` | `Stavka 4 – Replace an expression with a routine` | `Uslov if (preostalaMjesta < 0) preostalaMjesta = 0; zamijenjen je pozivom Math.Max(0, BrojIzvrsilaca - prihvacene).` |
| **7.** | `Posredna varijabla` | `Stavka 5 – Introduce an intermediate variable` | `Uvedena je varijabla oglasPopunjen, koja se koristi i za odluku o zatvaranju oglasa i kao povratna vrijednost, pa nestaju dva return iskaza (true / false).` |

### 4.2. Poređenje metrika (Poslije tuninga vs. Poslije refaktoringa)

| Metrika (Code Metrics) | Poslije Code Tuninga (Faza 3) | Poslije Refaktoringa (Faza 4) | Promjena ($\Delta$) |
| :--- | :---: | :---: | :---: |
| **Ciklomatska kompleksnost ($V(G)$)** | `13` | `2` | `-11` |
| **Broj linija koda (LOC)** | `28` | `14` | `-14` |
| **Indeks održavanja (MI)** | `46` | `56` | `+10` |

Vrijednosti se odnose na metodu `PrihvatiPonudu4` (LOC = Lines of Executable Code). Složenost je izdvajanjem raspoređena na pomoćne metode:

| Pomoćna metoda | CC | MI | LOC |
| :--- | :-: | :-: | :-: |
| `DajPrijavuNaCekanju` | 3 | 76 | 3 |
| `DajOglasZaPrihvatanje` | 4 | 71 | 4 |
| `RazvrstajPrijave` | 4 | 67 | 7 |
| `OdbijNajkasnijePrijave` | 3 | 68 | 6 |

Zbir CC svih pet metoda je 16, odnosno 3 više nego prije refaktoringa (13): svaka od četiri nove metode u formuli dobija svoju početnu jedinicu (+4), a `Math.Max` je uklonio jednu odluku (−1). Class Coupling metode `PrihvatiPonudu4` pao je sa 16 na 11.

**Screenshot finalnog stanja Code Metrics alata:**
![Code Metrics refaktoring](./dodatak-izvjestaju/Amina_Bukvic/code-metrics-refaktoring.png)

### 4.3. Zaključak o refaktoringu

**Kratka analiza (maksimalno 3 rečenice):** Refaktoring je smanjio CC metode `PrihvatiPonudu4` sa 13 na 2 i broj izvršnih linija sa 28 na 14, a MI je porastao sa 46 na 56, jer metoda sada samo opisuje tok prihvatanja i poziva dobro imenovane pomoćne metode, dok su jedan prolaz kroz prijave i redoslijed provjera iz tuninga zadržani. Logika nije nestala nego je raspoređena: nijedna pomoćna metoda nema CC veći od 4 ni MI manji od 67, pa se svaka može zasebno razumjeti i testirati. Svih 19 white-box test slučajeva prolazi i nad refaktorisanom verzijom, što potvrđuje da se ponašanje metode nije promijenilo.
