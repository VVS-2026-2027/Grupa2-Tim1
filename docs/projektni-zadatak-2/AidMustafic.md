# Izvještaj – Projektni zadatak II (Verifikacija i validacija softvera)

- **Ime i prezime studenta:** Aid Mustafić
- **Broj indeksa:** 19935
- **Tim / Grupa:** Grupa2-Tim1
- **Analizirana metoda:** `OglasUslugeController.Detalji()`

> **Napomena za studente:** Popunjavajte isključivo polja označena u uglastim zagradama `[...]`. Držite se ograničenja broja rečenica - duži generički tekstovi se neće čitati niti bodovati. Svi dokazi (slike, logovi) moraju biti commitovani u repozitorij u folderu `/dodatak_izvjestaju/ime_studenta`.

---

## 0. Proširenje metode

U slučaju da je kompleksnost odabrane metode manja od 7, potrebno je proširiti i obrazložiti na koji je način to urađeno. Metoda mora da se kompajlira.

## 1. McCabe metrika i kontrolni graf

**Početni Git commit hash (baseline):** `bbbf7a5`

### 1.1. Poređenje ručnog proračuna i IDE alata

| Metrika                               | Ručni proračun | Rezultat IDE alata (Code Metrics) | Napomena / Razlika                                                                                                                                                                                                                                         |
| :------------------------------------ | :------------: | :-------------------------------: | :--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| **Ciklomatska kompleksnost ($V(G)$)** |       10       |                43                 | Code Metrics dodatno broji svaki ?., ??, && i \|\|, te unutar mapiranja DTO-a i ViewModela, gdje operatori ?., ??, && i \|\| u njima samo određuju vrijednosti pojedinih svojstava, a tok izvršavanja uvijek ulazi u blok i izlazi iz njega na isti način. |
| **Broj linija koda (LOC)**            |       -        |                24                 | Lines of Executable Code                                                                                                                                                                                                                                   |
| **Indeks održavanja (MI)**            |       -        |                39                 | -                                                                                                                                                                                                                                                          |
| **Dubina nasljeđivanja / Coupling**   |       -        |                30                 | -                                                                                                                                                                                                                                                          |

### 1.2. Kontrolni graf i IDE Code Metrics

- **Rukom nacrtan kontrolni graf (CFG):**
  ![alt text](./dodatak-izvjestaju/Aid_Mustafic/mccabe_cfg.jpg)

| Čvor | Kod                                                                                          |
| :--: | :------------------------------------------------------------------------------------------- |
|  1   | `if (oglas is null)`                                                                         |
|  2   | `return NotFound();`                                                                         |
|  3   | `if (oglas.Ponude != null)`                                                                  |
|  4   | `foreach (var p in oglas.Ponude)`                                                            |
|  5   | `ponudeDto.Add(new PonudaDto { ... });`                                                      |
|  6   | `oglas.Kategorije?.` (da li je `Kategorije` null?)                                           |
|  7   | `?? new()`                                                                                   |
|  8   | `.Select(k => k.KategorijaID).ToList()`                                                      |
|  9   | `kategorijeIds.Any() ?`                                                                      |
|  10  | `await _ponudaUslugeService.DajProsjekCijenePoKategorijama(kategorijeIds)`                   |
|  11  | `: null`                                                                                     |
|  12  | `foreach (var p in ponudeDto.Where(p => p.Cijena.HasValue))`                                 |
|  13  | `prosjecnaCijenaKategorije.HasValue ?`                                                       |
|  14  | `p.RazlikaOdProsjeka = (decimal)p.Cijena!.Value - prosjecnaCijenaKategorije.Value`           |
|  15  | `p.RazlikaOdProsjeka = null`                                                                 |
|  16  | `var vm = new OglasUslugeDetaljiViewModel { ... };`                                          |
|  17  | `if (vm.JeVlasnik && oglas.StatusOglasa == Status.Isporuceno && trenutniKorisnikId != null)` |
|  18  | `if (izvrsenaPonuda != null)`                                                                |
|  19  | `vm.VecOcijenjen = !await _recenzijaService.MozeOstavitiRecenziju(...);`                     |
|  20  | Kraj metode (`return View(vm);`                                                              |

- **Screenshot IDE Code Metrics alata:**
  ![alt text](./dodatak-izvjestaju/Aid_Mustafic/code_metrics_panel.png)
- **Raspisane putanje u kontrolom grafu:**

| #   | Putanja                                                        | Nova pokrivena ivica  | Ulaz koji je izaziva                                                    |
| :-- | :------------------------------------------------------------- | :-------------------- | :---------------------------------------------------------------------- |
| P1  | 1→2→20                                                         | 1 -> 2                | Nepostojeći oglas                                                       |
| P2  | 1->3->6->7->9->11->12->16->17->20                              | osnovna,kratka        | Oglas postoji, Ponude = null, Kategorije = null, anoniman korisnik      |
| P3  | 1->3->4->6->7->9->11->12->16->17->20                           | 3->4, 4->6            | Ponude != null, ali prazna lista                                        |
| P4  | 1->3->4->5->4->6->7->9->11->12->16->17->20                     | 4->5, 5->4            | Jedna ponuda sa Cijena = null                                           |
| P5  | 1->3->4->5->4->6->8->9->11->12->16->17->20                     | 6->8, 8->9            | Kategorije != null, ali prazna lista                                    |
| P6  | 1->3->4->5->4->6->8->9->10->12->16->17->20                     | 9->10, 10->12         | Oglas ima jednu validnu kategoriju                                      |
| P7  | 1->3->4->5->4->6->8->9->10->12->13->15->12->16->17->20         | 12->13, 13->15,15->12 | Ponuda ima cijenu, a prosjek kategorije je null                         |
| P8  | 1->3->4->5->4->6->8->9->10->12->13->14->12->16->17->20         | 13->14, 14->12        | Prosjek kategorije je nenegativan broj                                  |
| P9  | 1->3->4->5->4->6->8->9->10->12->13->14->12->16->17->18->20     | 17->18, 18->20        | Korisnik je vlasnik, StatusOglasa je isporučen, a StatusPonude Odbijeno |
| P10 | 1->3->4->5->4->6->8->9->10->12->13->14->12->16->17->18->19->20 | 18->19, 19->20        | StatusPonude je prihvaćeno                                              |

### 1.3. Diskusija kvaliteta koda

**Kratka analiza (maksimalno 3 rečenice):** Ručni V(G) = 10 je na donjoj granici alarma za pojačanu kontrolu i podjelu modula, dok vrijednost 43 ukazuje na vrlo visoku logičku kompleksnost. Po normaliziranoj skali Visual Studija, indeks održavanja 39 ukazuje na dobro održljiv kod ali je bliži donjoj granici. Coupling od 30 tipova je umjeren, ali blizu upozorenja koji izdaje Visual Studio (40), što dodatno ukazuje da je metoda kandidat za refactoring.

---

## 2. White-box testiranje

**Git commit hash sa implementiranim testovima:** `5d4c2a6`

### 2.1. Primijenjene tehnike i pokrivenost (Code Coverage)

| Tehnika testiranja             | Primjenjiva? (Da/Ne) | Obrazloženje (ako nije primjenjiva)                                                                                              |                                                                                                                                                                                                                                                                                                                                                                          Naziv unit test metoda u kodu                                                                                                                                                                                                                                                                                                                                                                           |
| :----------------------------- | :------------------: | :------------------------------------------------------------------------------------------------------------------------------- | :------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------: |
| **Statement coverage**         |         `Da`         | /`                                                                                                                               |                                                                                                                                                                                                                                                                                      Detalji_PostojeciOglas_MapiraPodatkeOglasa, Detalji_OglasSaPonudom_MapiraPodatkeIzvrsioca, Detalji_PonudaBezIzvrsioca_KoristiZamjenskeVrijednosti, Detalji_IzvrsilacPoslaoPonudu_OznacavaDaJeVecPoslao                                                                                                                                                                                                                                                                                      |
| **Branch (Decision) coverage** |         `Da`         | `/``                                                                                                                             | Detalji_NepostojeciOglas_VracaNotFound, Detalji_OglasBezKategorija_NeTraziProsjekCijene, Detalji_PraznaListaPonuda_VracaPraznePonude, Detalji_PonudaBezCijene_RazlikaOdProsjekaJeNull, Detalji_PraznaListaKategorija_NeTraziProsjekCijene, Detalji_OglasSaKategorijomIPonudomBezCijene_TraziProsjekCijene, Detalji_NemaProsjekaKategorije_RazlikaJeNull, Detalji_PoznatProsjekKategorije_RacunaRazlikuCijeneOdProsjeka, Detalji_ZavrsenOglasBezPrihvacenePonude_NeProvjeravaRecenziju, Detalji_ZavrsenPosaoVlasnika_OdredjujeDaLiJeIzvrsilacVecOcijenjen, Detalji_KategorijeIzvrsioca_OdredjujuKategorijuUPonudi, Detalji_OglasSaMjestomIVlasnikom_MapiraPodatkeVlasnika, Detalji_KategorijeOglasaBezNaziva_NePrikazujuSe, Detalji_IsporucenOglasBezPonuda_NeProvjeravaRecenziju |
| **Condition coverage**         |         `Da`         | `/``                                                                                                                             |                                                                                                                                                                                                              Detalji_ZavrsenPosaoVlasnika_OdredjujeDaLiJeIzvrsilacVecOcijenjen, Detalji_DrugiKorisnikIsporucenOglas_NeProvjeravaRecenziju, Detalji_AktivanOglas_NeProvjeravaRecenziju, Detalji_AdministratorBezIdKorisnika_NeProvjeravaRecenziju, Detalji_UlogaKorisnika_OdredjujeMozeLiPoslatiPonudu, Detalji_VlasnistvoIliUlogaAdministratora_OdredjujeJeVlasnik                                                                                                                                                                                                               |
| **MCDC coverage**              |         `Da`         | `/``                                                                                                                             |                                                                                                                                                                                                              Detalji_ZavrsenPosaoVlasnika_OdredjujeDaLiJeIzvrsilacVecOcijenjen, Detalji_DrugiKorisnikIsporucenOglas_NeProvjeravaRecenziju, Detalji_AktivanOglas_NeProvjeravaRecenziju, Detalji_AdministratorBezIdKorisnika_NeProvjeravaRecenziju, Detalji_UlogaKorisnika_OdredjujeMozeLiPoslatiPonudu, Detalji_VlasnistvoIliUlogaAdministratora_OdredjujeJeVlasnik                                                                                                                                                                                                               |
| **Loop coverage**              |         `Da`         | `/``                                                                                                                             |                                                                                                                                                                                                                                                                              Detalji_PraznaListaPonuda_VracaPraznePonude, Detalji_PonudaBezCijene_RazlikaOdProsjekaJeNull, Detalji_DvijePonudeSaCijenom_RacunaRazlikuZaSvaku, Detalji_VisePonudaDijelomBezCijene_RacunaRazlikuSamoZaPonudeSaCijenom                                                                                                                                                                                                                                                                              |
| **Data flow coverage**         |         `Da`         | `/``                                                                                                                             |                                                                                                                                                                                                                                                                             Detalji_OglasBezKategorija_NeTraziProsjekCijene, Detalji_NemaProsjekaKategorije_RazlikaJeNull, Detalji_PoznatProsjekKategorije_RacunaRazlikuCijeneOdProsjeka, Detalji_OglasBezKategorijaSaPonudomSaCijenom_RazlikaJeNull                                                                                                                                                                                                                                                                             |
| **Path coverage**              |       `Da/Ne`        | `Puna pokrivenost puteva nije moguća jer dvije foreach petlje daju neograničen broj puteva. Testira se samo basis path coverage` |                                                                                                             Detalji_NepostojeciOglas_VracaNotFound, Detalji_OglasBezKategorija_NeTraziProsjekCijene, Detalji_PraznaListaPonuda_VracaPraznePonude, Detalji_PonudaBezCijene_RazlikaOdProsjekaJeNull, Detalji_PraznaListaKategorija_NeTraziProsjekCijene, Detalji_OglasSaKategorijomIPonudomBezCijene_TraziProsjekCijene, Detalji_NemaProsjekaKategorije_RazlikaJeNull, Detalji_PoznatProsjekKategorije_RacunaRazlikuCijeneOdProsjeka, Detalji_ZavrsenOglasBezPrihvacenePonude_NeProvjeravaRecenziju, Detalji_ZavrsenPosaoVlasnika_OdredjujeDaLiJeIzvrsilacVecOcijenjen                                                                                                             |

### 2.2. Dizajnirani testni slučajevi (Pregled)

| ID testa | Naziv unit test metode u kodu                                           | Ulazni parametri                                                                                          | Očekivani izlaz / ponašanje                                                                                                  | Koju granu / putanju pokriva (čvorovi sa CFG-a)                                                                            |
| -------- | ----------------------------------------------------------------------- | --------------------------------------------------------------------------------------------------------- | ---------------------------------------------------------------------------------------------------------------------------- | -------------------------------------------------------------------------------------------------------------------------- |
| TC-01    | `Detalji_NepostojeciOglas_VracaNotFound`                                | `id = 99` (oglas ne postoji)                                                                              | `NotFoundResult`                                                                                                             | Path P1: 1->2->20                                                                                                          |
| TC-02    | `Detalji_OglasBezKategorija_NeTraziProsjekCijene`                       | `Ponude = null`, `Kategorije = null`, oglas `Aktivan`                                                     | `ProsjecnaCijenaPonude = null`, servis prosjeka se ne poziva                                                                 | Path P2: 1->3->6->7->9->11->12->16->17->20                                                                                 |
| TC-03    | `Detalji_PraznaListaPonuda_VracaPraznePonude`                           | `Ponude = []`, `Kategorije = null`                                                                        | `vm.Ponude` je prazna                                                                                                        | Path P3: 1->3->4->6->7->9->11->12->16->17->20                                                                              |
| TC-04    | `Detalji_PonudaBezCijene_RazlikaOdProsjekaJeNull`                       | jedna ponuda sa `Cijena = null`, `Kategorije = null`                                                      | 1 ponuda, `RazlikaOdProsjeka = null`                                                                                         | Path P4: 1->3->4->5->4->6->7->9->11->12->16->17->20                                                                        |
| TC-05    | `Detalji_PraznaListaKategorija_NeTraziProsjekCijene`                    | kao TC-04, ali `Kategorije = []`                                                                          | `ProsjecnaCijenaPonude = null`, servis se ne poziva                                                                          | Path P5: 1->3->4->5->4->6->8->9->11->12->16->17->20                                                                        |
| TC-06    | `Detalji_OglasSaKategorijomIPonudomBezCijene_TraziProsjekCijene`        | jedna kategorija, ponuda sa `Cijena = null`, prosjek = 100                                                | `ProsjecnaCijenaPonude = 100`, `RazlikaOdProsjeka = null`                                                                    | Path P6: 1->3->4->5->4->6->8->9->10->12->16->17->20                                                                        |
| TC-07    | `Detalji_NemaProsjekaKategorije_RazlikaJeNull`                          | jedna kategorija, ponuda sa `Cijena = 130`, prosjek = `null`                                              | `RazlikaOdProsjeka = null`                                                                                                   | Path P7: 1->3->4->5->4->6->8->9->10->12->13->15->12->16->17->20                                                            |
| TC-08    | `Detalji_PoznatProsjekKategorije_RacunaRazlikuCijeneOdProsjeka`         | kao TC-07, ali prosjek = 100                                                                              | `ProsjecnaCijenaPonude = 100`, `RazlikaOdProsjeka = 30`                                                                      | Path P8: 1->3->4->5->4->6->8->9->10->12->13->14->12->16->17->20                                                            |
| TC-09    | `Detalji_ZavrsenOglasBezPrihvacenePonude_NeProvjeravaRecenziju`         | vlasnik, oglas `Isporuceno`, ponuda `Odbijeno`                                                            | `MozeOstavitiRecenziju` se ne poziva                                                                                         | Path P9: 1->3->4->5->4->6->8->9->10->12->13->15->12->16->17->18->20                                                        |
| TC-10    | `Detalji_ZavrsenPosaoVlasnika_OdredjujeDaLiJeIzvrsilacVecOcijenjen`     | vlasnik, oglas `Isporuceno`, ponuda `Isporuceno`; `MozeOstaviti` = true / false                           | `VecOcijenjen` = false / true                                                                                                | Path P10: 1->3->4->5->4->6->8->9->10->12->13->15->12->16->17->18->19->20; MC/DC čvor 17: T1 (A=T, B=T, C=T)                |
| TC-11    | `Detalji_DrugiKorisnikIsporucenOglas_NeProvjeravaRecenziju`             | prijavljen drugi korisnik, oglas `Isporuceno`, ponuda `Isporuceno`                                        | `MozeOstavitiRecenziju` se ne poziva, `VecOcijenjen = false`                                                                 | MC/DC čvor 17: T2 (A=F); 1->3->4->5->4->6->8->9->10->12->13->15->12->16->17->20                                            |
| TC-12    | `Detalji_AktivanOglas_NeProvjeravaRecenziju`                            | vlasnik, oglas `Aktivan`, ponuda `Prihvaceno`                                                             | `MozeOstavitiRecenziju` se ne poziva                                                                                         | MC/DC čvor 17: T3 (B=F); 1->3->4->5->4->6->8->9->10->12->13->15->12->16->17->20                                            |
| TC-13    | `Detalji_AdministratorBezIdKorisnika_NeProvjeravaRecenziju`             | korisnik s ulogom `Administrator`, bez id-a; oglas `Isporuceno`, ponuda `Isporuceno`                      | `MozeOstavitiRecenziju` se ne poziva, `VecOcijenjen = false`                                                                 | MC/DC čvor 17: T4 (C=F); 1->3->4->5->4->6->8->9->10->12->13->15->12->16->17->20                                            |
| TC-14    | `Detalji_UlogaKorisnika_OdredjujeMozeLiPoslatiPonudu`                   | (m1, Majstor), (f1, Firma), (v2, Klijent), (v1, Majstor)                                                  | true, true, false, false                                                                                                     | Condition / MC/DC za MozeApplicirati (čvor 16); 1->3->6->7->9->11->12->16->17->20                                          |
| TC-15    | `Detalji_VlasnistvoIliUlogaAdministratora_OdredjujeJeVlasnik`           | (v1, Klijent), (v2, Administrator), (v2, Klijent)                                                         | true, true, false                                                                                                            | Condition / MC/DC za JeVlasnik (čvor 16); 1->3->6->7->9->11->12->16->17->20                                                |
| TC-16    | `Detalji_DvijePonudeSaCijenom_RacunaRazlikuZaSvaku`                     | 2 ponude (130, 80), jedna kategorija, prosjek = 100                                                       | razlike 30 i -20                                                                                                             | Loop: 2 prolaza kroz obje petlje; 1->3->(4->5)×2->4->6->8->9->10->12->(13->14->12)×2->16->17->20                           |
| TC-17    | `Detalji_VisePonudaDijelomBezCijene_RacunaRazlikuSamoZaPonudeSaCijenom` | 5 ponuda (130, null, 90, null, 100), prosjek = 100                                                        | razlike 30, null, -10, null, 0                                                                                               | Loop: m prolaza (5 kroz prvu, 3 kroz drugu petlju); 1->3->(4->5)×5->4->6->8->9->10->12->(13->14->12)×3->16->17->20         |
| TC-18    | `Detalji_OglasBezKategorijaSaPonudomSaCijenom_RazlikaJeNull`            | ponuda sa `Cijena = 130`, `Kategorije = null`                                                             | `RazlikaOdProsjeka = null`, servis se ne poziva                                                                              | Data flow: DU par (def 11, p-use 13->15); 1->3->4->5->4->6->7->9->11->12->13->15->12->16->17->20                           |
| TC-19    | `Detalji_KategorijeIzvrsioca_OdredjujuKategorijuUPonudi`                | izvršilac sa `Kategorije = []` / stavka sa `Kategorija = null` / kategorija `"Vodoinstalacije"`           | `IzvrsilacKategorija` = null / null / `"Vodoinstalacije"`                                                                    | Branch coverage: lanac `?.` u čvoru 5 (linija 584, 5 grana); 1->3->4->5->4->6->8->9->10->12->13->15->12->16->17->20        |
| TC-20    | `Detalji_OglasSaMjestomIVlasnikom_MapiraPodatkeVlasnika`                | oglas sa `Mjesto = "Sarajevo"`, postavljen `VlasnikOglasa`, `FindByIdAsync(v1)` vraća korisnika `"vedad"` | `Lokacija = "Sarajevo"`, `VlasnikUsername = "vedad"`, `VlasnikDisplayName = "Vedad Vlasnić"`, `VlasnikSlika = "vlasnik.png"` | Branch coverage: `?.` za mjesto i vlasnika u čvoru 16 (linije 617, 623–625, 4 grane); 1->3->4->6->8->9->10->12->16->17->20 |
| TC-21    | `Detalji_KategorijeOglasaBezNaziva_NePrikazujuSe`                       | kategorije oglasa: jedna sa `Kategorija = null`, jedna sa `Naziv = null`                                  | `vm.Kategorije` je prazna                                                                                                    | Branch coverage: lambda `k.Kategorija?.Naziv ?? ""` u čvoru 16 (linija 621, 2 grane); 1->3->4->6->8->9->10->12->16->17->20 |
| TC-22    | `Detalji_IsporucenOglasBezPonuda_NeProvjeravaRecenziju`                 | vlasnik, oglas `Isporuceno`, `Ponude = null`, `Kategorije = null`                                         | `VecOcijenjen = false`, `MozeOstavitiRecenziju` se ne poziva                                                                 | Branch coverage:: `oglas.Ponude?.` u čvoru 18 (linija 638, 1 grana); 1->3->6->7->9->11->12->16->17->18->20                 |

### 2.3. Dokaz izvršavanja i pokrivenosti

**Screenshot Test Runner-a i Code Coverage alata:**
`![alt text](./dodatak-izvjestaju/Aid_Mustafic/test_explorer.png)

Za potpun branch coverage, bilo je potrebno dodati još 4 TC-a, koji testiraju ?., lambda i ?? operatore.
![alt text](./dodatak-izvjestaju/Aid_Mustafic/coverlet_coverage.png)

---

## 3. Code Tuning (Optimizacija performansi)

**Alat korišten za mjerenje:** `BenchmarkDotNet, 131 072 poziva po ~15 iteracija, oglas sa 100 ponuda`

### 3.1. Pregled primijenjenih tehnika i rezultata mjerenja

| Faza / Tehnika tuninga                        | Git Commit Hash | Opis izmjene (1 rečenica)                                                                 | Vrijeme izvršavanja ($\mu s$ ) | Alocirana memorija (KB) | McCabe ($V(G)$) | Indeks održavanja (MI) |
| :-------------------------------------------- | :-------------: | :---------------------------------------------------------------------------------------- | :----------------------------: | :---------------------: | :-------------: | :--------------------: |
| **0. Baseline (prije tuninga)**               |    `5d4c2a6`    | Početno stanje metode                                                                     |         30.21 $\mu s$          |       `77.15 KB`        |      `43`       |          `39`          |
| **1. Lazy evaluacija**                        |    `512a744`    | `UserName atribut Izvrsioca se pretražuje samo kada nije već u memoriji`                  |          6.71 $\mu s$          |       `24.02 KB`        |      `45`       |          `39`          |
| **2. Jamming**                                |    `7690098`    | `Druga foreach petlja i evaluacija par atributa ViewModela ubačeno u prvu foreach petlju` |          5.18 $\mu s$          |       `23.79 KB`        |      `45`       |          `40`          |
| **3. Prekid provjere čim je rezultat poznat** |    `dccd194`    | `Iskorištena kratkospojna evaluacija, postavljanjem jeftinijeg uslova prije skupljeg`     |         5.086 $\mu s$          |       `23.71 KB`        |      `45`       |          `40`          |

### 3.2. Diskusija (Performanse vs. Kvalitet koda)

**Git commit hash sa implementiranim promjenama:** `b02554b`
**Kratka analiza (maksimalno 4 rečenice):** `Najveći dobitak donosi lazy evaluacija, koja metodu ubrzava 4,5 puta i smanjuje alociranu memoriju 3,2 puta. Jamming i prekid provjere daju blaže optimizacije, koje bi bile osjetnije tek kod oglasa sa mnogo više ponuda, ukoliko aplikacija uopće bude imala potrebu za prikazom takve stranice. Lazy evaluacija je dodala ?. i ?? operatore koji podižu CC sa 43 na 45, kod jamminga su se novi uslovi u petlji i brisanje druge petlje sa LINQ pozivima međusobno poništili, a prekid provjere je samo preraspodijelio postojeće uslove. Na kraju, uz praktično istu CC (45 naspram 43) i MI (40 naspram 39), dobijamo metodu koja je oko 6 puta brža i troši oko 3 puta manje memorije.`

---

## 4. Refaktoring

**Finalni Git commit hash (nakon refaktoringa):** `23df8a8`

### 4.1. Pregled refaktoring koraka po checklisti

| Redni br. | Naziv refaktoring tehnike | Stavka iz checkliste (Predavanje 8-1)                                              | Kratki opis promjene u kodu                                                                                                                                               |
| :-------: | :------------------------ | :--------------------------------------------------------------------------------- | :------------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
|  **1.**   | `Extract Method`          | `Stavka 21 - Extract a routine`                                                    | `Incijalilzacija DTO objekta ponude se izdvaja u pomoćnu metodu. Tako, sve logika mapiranja atributa se izbacuje iz ove metode, koja čuva samo potrebnu poslovnu logiku.` |
|  **2.**   | `Extract Method`          | `Stavka 21 – Extract a routine`                                                    | `Lazy evaluacija username-a sadrži 4 operatora, što je teško za čitati i diže CC. Izdvaja se u posebnu metodu`                                                            |
|  **3.**   | `Extract Method`          | `Stavka 21 – Extract a routine`                                                    | `Računanje prosječne cijene za kategoriju samo po sebi dodaje 3 grane u CFG. Izdvaja se u posebnu metodu.`                                                                |
|    4.     | `Extract Method`          | `Stavka 21 - Extract a routine`                                                    | `Inicijalizacija i  logika atribuisanja ViewModela se izdvaja i održava u  pomoćnoj metodi`                                                                               |
|    5.     | `Boolean funkcija`        | `Stavka 15 – Move a complex boolean expression into a well-named boolean function` | `Dva kompleksna uslova se izdvajaju u pomoćne metode`                                                                                                                     |
|    6.     | `Posredna varijabla`      | `Stavka 5 – Introduce an intermediate variable`                                    | `Jedan izraz koji određuje da li je korisnik vlasnik oglasa se koristi na više mjesta, izdvaja se u posebnu varijablu`                                                    |
|    7.     | `Imenovana konstanta`     | `Stavka 1 – Replace a magic number with a named constant`                          | `Korisnićke uloge koriste već definisan enum iz projekta`                                                                                                                 |

### 4.2. Poređenje metrika (Poslije tuninga vs. Poslije refaktoringa)

| Metrika (Code Metrics)                | Poslije Code Tuninga (Faza 3) | Poslije Refaktoringa (Faza 4) | Promjena ($\Delta$) |
| :------------------------------------ | :---------------------------: | :---------------------------: | :-----------------: |
| **Ciklomatska kompleksnost ($V(G)$)** |             `45`              |              `8`              |        `-37`        |
| **Broj linija koda (LOC)**            |             `23`              |             `18`              |        `-5`         |
| **Indeks održavanja (MI)**            |             `40`              |             `52`              |        `+12`        |

Vrijednosti se odnose na metodu `Detalji4` (LOC = Lines of Executable Code). Složenost je izdvajanjem raspoređena na pomoćne metode:

| Pomoćna metoda             | CC  | MI  | LOC |
| :------------------------- | :-: | :-: | :-: |
| `MapirajPonudu`            | 14  | 78  |  1  |
| `KreirajViewModel`         | 14  | 64  |  4  |
| `DajUsernameIzvrsioca`     |  5  | 87  |  1  |
| `DajProsjekCijene`         |  4  | 75  |  3  |
| `TrebaProvjeritiRecenziju` |  4  | 87  |  1  |
| `JeIzvrsenaPonuda`         |  2  | 89  |  1  |

Zbir CC svih sedam metoda je 51, odnosno 6 više nego prije refactoringa (45), jer svaka od šest novih metoda u formuli dobija svoju početnu jedinicu.

**Screenshot finalnog stanja Code Metrics alata:**
![Code Metrics refaktoring](./dodatak-izvjestaju/Aid_Mustafic/code_metrics_after_refactor.png)

### 4.3. Zaključak o refaktoringu

**Kratka analiza (maksimalno 3 rečenice):** `Refactoring je smanjio CC metode Detalji4 sa 45 na 8 i broj izvršnih linija sa 23 na 18, a MI je porastao sa 40 na 52, jer metoda sada samo usmjerava tok i poziva dobro imenovane pomoćne metode, dok su lazy evaluacija, jedna petlja i redoslijed uslova iz tuninga zadržani. Logika je raspoređena i bolje održava Single Responsibility: ukupni CC je 51 umjesto 45, ali je svaka metoda zasebno čitljiva i testabilna.`
