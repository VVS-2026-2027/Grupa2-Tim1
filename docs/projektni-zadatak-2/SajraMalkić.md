# Izvještaj – Projektni zadatak II (Verifikacija i validacija softvera)

- **Ime i prezime studenta:** Sajra Malkić
- **Broj indeksa:** 20120
- **Tim / Grupa:** Grupa2-Tim1
- **Analizirana metoda:** `PortfolioService.DajPrikazSlike()`

---

## 0. Proširenje metode

Originalna metoda imala je CC = 4 (Visual Studio) i MI = 58, te nije imala eksplicitnu petlju. `FindIndex` je zamijenjen ručnom petljom i dodane su provjere `slikaID <= 0`, praznog portfolija i URL-a tražene slike. Slike bez URL-a se preskaču, a pozicija, ukupan broj i broj slika s opisom računaju se petljom samo nad slikama s URL-om.

## 1. McCabe metrika i kontrolni graf

**Početni Git commit hash (baseline):** `ccf3ac3`

### 1.1. Poređenje ručnog proračuna i IDE alata

| Metrika | Ručni proračun | Rezultat IDE alata | Napomena / Razlika |
| --- | --- | --- | --- |
| **Ciklomatska kompleksnost (V(G))** | 16 | 17 | Visual Studio broji i operator `??` koji samo bira vrijednost. |
| **Broj linija koda (LOC)** | - | 32 | - |
| **Indeks održavanja (MI)** | - | 43 | - |
| **Dubina nasljeđivanja / Coupling** | - | 1 / 16 | - |

Ručno: V(G) = E − N + 2 = 49 − 35 + 2 = 16; provjera: 15 odluka + 1 = 16.

### 1.2. Kontrolni graf i IDE Code Metrics

![Kontrolni graf](dodatak-izvjestaju/Sajra_Malkic/graf.png)

**Legenda čvorova:**

| Čvor | Kod u metodi `DajPrikazSlike` |
| :---: | --- |
| 1 | `ThrowIfNullOrWhiteSpace(izvrsilacID); if (slikaID <= 0)` |
| 2 | `throw new ArgumentOutOfRangeException(...)` |
| 3 | `var izvrsilac = await ...DajProfilPoIdAsync(izvrsilacID) ??` (da li je `izvrsilac` null?) |
| 4 | `throw new KeyNotFoundException(...)` (majstor ne postoji) |
| 5 | `var slike = (izvrsilac.SlikePortfolija ?? new ...).OrderBy(...).ToList(); if (slike.Count == 0)` |
| 6 | `throw new KeyNotFoundException(...)` (portfolio je prazan) |
| 7 | `var i = -1; int j = 0` |
| 8 | `j < slike.Count` (uslov petlje pretrage) |
| 9 | `if (slike[j].PortfolioSlikaID == slikaID)` |
| 10 | `i = j` |
| 11 | `j++` (povratak na čvor 8) |
| 12 | `if (i < 0)` |
| 13 | `throw new KeyNotFoundException(...)` (slika nije u portfoliju) |
| 14 | `var slika = slike[i]; if (string.IsNullOrEmpty(slika.URL))` |
| 15 | `throw new KeyNotFoundException(...)` (slika nema URL) |
| 16 | `var ukupno = 0; var pozicija = 0; var brojSaOpisom = 0; int j = 0` |
| 17 | `j < slike.Count` (uslov petlje brojanja) |
| 18 | `if (string.IsNullOrEmpty(slike[j].URL))` (T: `continue`) |
| 19 | `ukupno++; if (slike[j].PortfolioSlikaID <= slikaID)` |
| 20 | `pozicija++` |
| 21 | `if (!string.IsNullOrWhiteSpace(slike[j].Opis))` |
| 22 | `brojSaOpisom++` |
| 23 | `j++` (povratak na čvor 17) |
| 24 | `int? prethodna = null, naredna = null; int k = 1` |
| 25 | `k < slike.Count` (uslov petlje za prethodnu sliku) |
| 26 | `var kandidat = slike[(i - k + slike.Count) % slike.Count]; if (string.IsNullOrEmpty(kandidat.URL))` |
| 27 | `prethodna = kandidat.PortfolioSlikaID; break` |
| 28 | `continue; k++` (povratak na čvor 25) |
| 29 | `int k = 1` |
| 30 | `k < slike.Count` (uslov petlje za narednu sliku) |
| 31 | `var kandidat = slike[(i + k) % slike.Count]; if (string.IsNullOrEmpty(kandidat.URL))` |
| 32 | `naredna = kandidat.PortfolioSlikaID; break` |
| 33 | `continue; k++` (povratak na čvor 30) |
| 34 | `return new PrikazPortfolioSlikeDto {...}` |
| 35 | Kraj metode |

Operator `??` u čvoru 5 samo bira vrijednost i ne prekida metodu, pa nije crtan kao odluka.

![Code Metrics baseline](dodatak-izvjestaju/Sajra_Malkic/code-metrics-baseline.png)

**Bazne putanje** (petlja je upisana jednim prolazom):

| Putanja | Čvorovi |
| --- | --- |
| P1 | 1-3-5-7-8-9-10-11-8-12-14-16-17-18-19-20-21-22-23-17-24-25-26-27-29-30-31-32-34-35 |
| P2 | 1-2-35 |
| P3 | 1-3-4-35 |
| P4 | 1-3-5-6-35 |
| P5 | 1-3-5-7-8-12-14-16-17-18-19-20-21-22-23-17-24-25-26-27-29-30-31-32-34-35 (neizvodljiva) |
| P6 | 1-3-5-7-8-9-11-8-12-14-16-17-18-19-20-21-22-23-17-24-25-26-27-29-30-31-32-34-35 |
| P7 | 1-3-5-7-8-9-11-8-12-13-35 |
| P8 | 1-3-5-7-8-9-10-11-8-12-14-15-35 |
| P9 | 1-3-5-7-8-9-10-11-8-12-14-16-17-24-25-26-27-29-30-31-32-34-35 (neizvodljiva) |
| P10 | 1-3-5-7-8-9-10-11-8-12-14-16-17-18-23-17-24-25-26-27-29-30-31-32-34-35 |
| P11 | 1-3-5-7-8-9-10-11-8-12-14-16-17-18-19-21-22-23-17-24-25-26-27-29-30-31-32-34-35 |
| P12 | 1-3-5-7-8-9-10-11-8-12-14-16-17-18-19-20-21-23-17-24-25-26-27-29-30-31-32-34-35 |
| P13 | 1-3-5-7-8-9-10-11-8-12-14-16-17-18-19-20-21-22-23-17-24-25-29-30-31-32-34-35 |
| P14 | 1-3-5-7-8-9-10-11-8-12-14-16-17-18-19-20-21-22-23-17-24-25-26-28-25-29-30-31-32-34-35 |
| P15 | 1-3-5-7-8-9-10-11-8-12-14-16-17-18-19-20-21-22-23-17-24-25-26-27-29-30-34-35 |
| P16 | 1-3-5-7-8-9-10-11-8-12-14-16-17-18-19-20-21-22-23-17-24-25-26-27-29-30-31-33-30-34-35 |

P5 i P9 (petlja bez prolaza) su neizvodljive, jer prazan portfolio ranije baca izuzetak. Ne uvode nove ivice, a navedene su uz ostale bazne putanje.

### 1.3. Diskusija kvaliteta koda

Metoda na jednom mjestu radi validaciju, pretragu, brojanje i traženje susjednih slika. V(G) = 16 je u umjerenom opsegu (11–20), a MI = 43 i dalje u zelenoj zoni. Dvije gotovo iste petlje za susjedne slike su kandidat za refaktoring.

---

## 2. White-box testiranje

**Git commit hash sa implementiranim testovima:** `cd9a3a9`

### 2.1. Primijenjene tehnike i pokrivenost

| Tehnika testiranja | Primjenjiva? | Obrazloženje | Naziv unit test metoda u kodu |
| --- | --- | --- | --- |
| **Statement coverage** | Da | / | T01–T10 |
| **Branch (Decision) coverage** | Da | / | T01–T10 |
| **Condition coverage** | Ne | Nema složenih uslova (`&&`, `\|\|`). | / |
| **MCDC coverage** | Ne | Nema složenih uslova. | / |
| **Loop coverage** | Da | 0 prolaza (petlje za susjedne slike), te 1, 2 i 3 prolaza. Pretraga i brojanje ne mogu imati 0 prolaza. Petlje nemaju fiksan maksimum, pa se n−1, n i n+1 ne testiraju. | T06, T04, T07 |
| **Data flow coverage** | Da | All-uses: izvodljivi DU parovi za `i`, brojače, `prethodna` i `naredna` (tabela ispod). | T04–T08 |
| **Path coverage** | Da (basis path) | Puni path coverage nije moguć zbog petlji. | T01–T09 |

**Data flow (all-uses):**

| Varijabla | DU par (def → upotreba) | Test |
| --- | --- | --- |
| `i` | 7 (= −1) → p-use 12 (true) | T04 |
| `i` | 10 → p-use 12 (false), c-use 14 | T05, T06 |
| `i` | 10 → c-use 26 i c-use 31 | T07 |
| `ukupno` | 16 (= 0) → c-use 19 (prvi `ukupno++`) | T06 |
| `ukupno` | 19 → c-use 19 (sljedeći prolaz) | T07 |
| `ukupno` | 19 → c-use 34 | T06 |
| `pozicija` | 16 (= 0) → c-use 20 | T06 |
| `pozicija` | 20 → c-use 20 (sljedeći prolaz) | T07 |
| `pozicija` | 20 → c-use 34 | T06 |
| `brojSaOpisom` | 16 (= 0) → c-use 22 | T06 |
| `brojSaOpisom` | 22 → c-use 22 (sljedeći prolaz) | T07 |
| `brojSaOpisom` | 22 → c-use 34 | T07 |
| `brojSaOpisom` | 16 (= 0) → c-use 34, bez prolaza kroz čvor 22 | T08 |
| `prethodna` | 24 (= null) → c-use 34 | T06 |
| `prethodna` | 27 → c-use 34 | T07 |
| `naredna` | 24 (= null) → c-use 34 | T06 |
| `naredna` | 32 → c-use 34 | T07 |

Neizvodljivi parovi: `i` 7 → 14, 26 i 31 (za `i` = −1 metoda baca izuzetak u čvoru 13), `i` 10 → 12 (true) (pronađeni indeks nije negativan), te `ukupno` i `pozicija` 16 → 34 (tražena slika ima URL, pa se uvijek broji).

### 2.2. Dizajnirani testni slučajevi

Izlaz je u formatu: prethodna, naredna, pozicija, ukupno, broj s opisom.

| ID testa | Naziv unit test metode | Ulazni parametri | Očekivani izlaz | Putanja (čvorovi) |
| --- | --- | --- | --- | --- |
| TC-01 | `T01_SlikaIdNula_Baca` | slikaID = 0 | ArgumentOutOfRangeException | 1→2→35 |
| TC-02 | `T02_NepostojeciMajstor_Baca` | majstor ne postoji | KeyNotFoundException | 1→3→4→35 |
| TC-03 | `T03_PortfolioNull_Baca` | portfolio null | KeyNotFoundException | 1→3→5→6→35 |
| TC-04 | `T04_SlikaNijeUPortfoliju_Baca` | slike 1, 2; tražena 99 | KeyNotFoundException | 1→3→5→7→8→9→11→8→9→11→8→12→13→35 |
| TC-05 | `T05_TrazenaSlikaBezUrl_Baca` | slika 2 bez URL-a; tražena 2 | KeyNotFoundException | 1→3→5→7→8→9→11→8→9→10→11→8→12→14→15→35 |
| TC-06 | `T06_JednaSlika_NemaSusjednih` | jedna slika s opisom | null, null, 1, 1, 1 | 1→3→5→7→8→9→10→11→8→12→14→16→17→18→19→20→21→22→23→17→24→25→29→30→34→35 |
| TC-07 | `T07_TriSlike_Sredina` | 1 (opis), 2, 3 (opis); tražena 2 | 1, 3, 2, 3, 2 | 1→3→5→7→8→9→11→8→9→10→11→8→9→11→8→12→14→16→17→18→19→20→21→22→23→17→18→19→20→21→23→17→18→19→21→22→23→17→24→25→26→27→29→30→31→32→34→35 |
| TC-08 | `T08_PrethodnaPreskaceBezUrl` | 2 bez URL-a; tražena 3 | 1, 1, 2, 2, 0 | 1→3→5→7→8→9→11→8→9→11→8→9→10→11→8→12→14→16→17→18→19→20→21→23→17→18→23→17→18→19→20→21→23→17→24→25→26→28→25→26→27→29→30→31→32→34→35 |
| TC-09 | `T09_NarednaPreskaceBezUrl` | 2 bez URL-a; tražena 1 | 3, 3, 1, 2, 0 | 1→3→5→7→8→9→10→11→8→9→11→8→9→11→8→12→14→16→17→18→19→20→21→23→17→18→23→17→18→19→21→23→17→24→25→26→27→29→30→31→33→30→31→32→34→35 |
| TC-10 | `T10_OstaleBezUrl_SusjedneNull` | 1, 2 bez URL-a; tražena 1 | null, null, 1, 1, 0 | 1→3→5→7→8→9→10→11→8→9→11→8→12→14→16→17→18→19→20→21→23→17→18→23→17→24→25→26→28→25→29→30→31→33→30→34→35 |
| TC-11 | `T11_PrazanId_Baca` | izvrsilacID prazan | ArgumentException | 1 (izuzetak iz pozvane metode, nije ivica grafa) |

### 2.3. Dokaz izvršavanja i pokrivenosti

Pokrivenost klase `PortfolioService` je 100% linija (60/60) i 100% grana (32/32). Skripta pokreće sve testove, pa u pokrivenost ulaze i raniji testovi servisa.

![Testovi](dodatak-izvjestaju/Sajra_Malkic/testovi.png)

![Pokrivenost](dodatak-izvjestaju/Sajra_Malkic/pokrivenost.png)

![Obojeni kod 1](dodatak-izvjestaju/Sajra_Malkic/pokrivenost-kod1.png)

![Obojeni kod 2](dodatak-izvjestaju/Sajra_Malkic/pokrivenost-kod2.png)

![Obojeni kod 3](dodatak-izvjestaju/Sajra_Malkic/pokrivenost-kod3.png)

---

## 3. Code Tuning (Optimizacija performansi)

**Alat korišten za mjerenje:** `Stopwatch` i `GC.GetTotalAllocatedBytes`, 5 serija po 100.000 poziva, Release konfiguracija. U tabeli je medijan tri pokretanja.

**Okruženje:** Intel Core i5-1135G7 @ 2.40 GHz, 15,7 GB RAM, .NET SDK 8.0.400.

Vremena uključuju trošak Moq mocka, a za svaku seriju pravi se novi mock. Ranija pokretanja su ponovljena zbog velikog variranja rezultata.

### 3.1. Pregled primijenjenih tehnika i rezultata mjerenja

| Faza / Tehnika tuninga | Git Commit Hash | Opis izmjene | Vrijeme (µs) | Memorija (B) | V(G) | MI |
| --- | --- | --- | --- | --- | --- | --- |
| **0. Baseline** | `ccf3ac3` | Početno stanje metode. | 2,133 | 2069 | 17 | 43 |
| **1. Prekid provjere čim je rezultat poznat** | `63081f9` | `DajPrikazSlike2`: pretraga staje na prvom pogotku (`break`). | 2,072 | 2069 | 17 | 42 |
| **2. Minimiziranje rada unutar petlje** | `94018f5` | `DajPrikazSlike3`: `slike.Count` se čita jednom, prije petlji. | 2,080 | 2069 | 17 | 42 |
| **3. Eliminacija zajedničkih podizraza** | `4550424` | `DajPrikazSlike4`: `slike[j]` se čuva u lokalnoj varijabli. | 2,131 | 2069 | 17 | 42 |

![Code Metrics tuning](dodatak-izvjestaju/Sajra_Malkic/code-metrics-tuning.png)

![Mjerenje](dodatak-izvjestaju/Sajra_Malkic/mjerenje.png)

### 3.2. Diskusija (Performanse vs. Kvalitet koda)

**Git commit hash sa implementiranim promjenama:** `4550424`

Nijedna tehnika nije dala mjerljivo ubrzanje: medijani su između 2,07 i 2,13 µs, što je manje od variranja samog baseline-a (1,93–2,56 µs). Memorija je ostala 2069 B po pozivu jer tehnike ne mijenjaju šta se alocira, a vrijeme vjerovatno dominiraju sortiranje i Moq mock. V(G) je ostao 17 jer nije dodana nijedna odluka. MI je blago pao (43 → 42), uz porast izvršnih linija sa 32 na 36.

---

## 4. Refaktoring

**Finalni Git commit hash (nakon refaktoringa):** `cafcfe6`

### 4.1. Pregled refaktoring koraka po checklisti

| Redni br. | Naziv refaktoring tehnike | Stavka iz checkliste | Kratki opis promjene u kodu |
| --- | --- | --- | --- |
| **1.** | Extract a routine | Stavka 21 | Izdvojene `DajSortiraneSlike`, `NadjiIndeks` i `Prebroji`. |
| **2.** | Combine similar routines by parameterizing them | Stavka 28 | Dvije petlje za susjedne slike spojene u `NadjiSusjednu` s parametrom `smjer`. |
| **3.** | Use break or return instead of a loop control variable | Stavka 17 | `NadjiIndeks` i `NadjiSusjednu` vraćaju rezultat pomoću `return`. |

### 4.2. Poređenje metrika

| Metrika (Code Metrics) | Poslije Code Tuninga (Faza 3) | Poslije Refaktoringa (Faza 4) | Promjena (Δ) |
| --- | --- | --- | --- |
| **Ciklomatska kompleksnost (V(G))** | 17 | 3 | −14 |
| **Broj linija koda (LOC)** | 36 | 8 | −28 |
| **Indeks održavanja (MI)** | 42 | 61 | +19 |

Logika je raspoređena na pomoćne metode:

| Metoda | CC | MI | LOC |
| --- | --- | --- | --- |
| `DajSortiraneSlike` | 4 | 69 | 5 |
| `NadjiIndeks` | 3 | 72 | 4 |
| `Prebroji` | 5 | 62 | 9 |
| `NadjiSusjednu` | 3 | 69 | 5 |

![Code Metrics refaktoring](dodatak-izvjestaju/Sajra_Malkic/code-metrics-refaktoring.png)

### 4.3. Zaključak o refaktoringu

Izdvajanjem metoda CC glavne metode pao je sa 17 na 3, a MI porastao sa 42 na 61. Logika je raspoređena na manje metode s jasnim nazivima, od kojih nijedna nema CC veći od 5. Svi testovi i dalje prolaze nad svih pet verzija (73/73).
