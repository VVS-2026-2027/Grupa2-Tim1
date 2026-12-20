# Izvještaj – Projektni zadatak II (Verifikacija i validacija softvera)

* **Ime i prezime studenta:** Emina Vatrić
* **Broj indeksa:** 19936
* **Tim / Grupa:** Grupa 2, Tim 1
* **Analizirana metoda:** `JacinaLozinke.Procijeni()`

---

## 0. Proširenje metode

Originalna metoda je imala CC 6 u Code Metrics alatu jer je bodovanje bilo izdvojeno u `IzracunajBodove`, a jedina petlja je bila skrivena u `Any(...)`. Bodovanje je premješteno u `Procijeni` kao jedna `for` petlja kroz znakove koja broji cifre, velika slova, mala slova i specijalne znakove. Dodana su pravila: dodatni bod za dužinu ≥ 12 i kazna od jednog boda za tri ista znaka zaredom (`aaa`) ili rastući niz (`abc`, `123`), koja se provjerava u istoj petlji. Bod za veliko slovo sada traži i veliko i malo slovo, pa se brojač malih slova stvarno koristi. Testovi iz Taska 2 čiji su ulazi sadržavali niz `abcdefg` dobili bi kaznu, pa im je ulaz zamijenjen nizom bez obrasca (npr. `Planina1!`), a očekivani rezultat je ostao isti. Iz istog razloga je ažuriran i test kontrolera `ProcijeniJacinuLozinke_JakaLozinka_VracaJsonSaJacinom` u `AccountControllerTests`.

## 1. McCabe metrika i kontrolni graf

**Početni Git commit hash (baseline):** `0078405`

### 1.1. Poređenje ručnog proračuna i IDE alata

| Metrika | Ručni proračun | Rezultat IDE alata (Code Metrics) | Napomena / Razlika |
| :--- | :---: | :---: | :--- |
| **Ciklomatska kompleksnost ($V(G)$)** | `16` | `22` | VS dodatno broji 2 operatora \|\| u ranoj provjeri (linija 41), && u istiZnakovi i rastuciNiz (linije 60–61), \|\| u odluci 14 (linija 62) i && u odluci 23 (linija 70), koje kontrolni graf ne prikazuje kao zasebne odluke: 16 + 6 = 22. |
| **Broj linija koda (LOC)** | - | `25` | - |
| **Indeks održavanja (MI)** | - | `46` | - |
| **Dubina nasljeđivanja / Coupling** | - | `1 / 2` | - |

Ručno: N = 34 čvora (uključujući Kraj), E = 48 ivica, V(G) = 48 − 34 + 2 = 16. Provjera: 15 odluka (čvorovi 2, 5, 6, 8, 10, 13, 14, 17, 19, 21, 23, 25, 27, 29, 31) + 1 = 16.

### 1.2. Kontrolni graf i IDE Code Metrics
* **Rukom nacrtan kontrolni graf (CFG):**
 ![CFG](dodatak-izvjestaju/Emina_Vatric/cfg.png)

**Legenda čvorova:**

| Čvor | Kod u metodi `Procijeni` |
| :---: | :--- |
| 1 | `ThrowIfNullOrWhiteSpace(lozinka); var bezRazmaka = UkloniRazmake(lozinka);` |
| 2 | `if (SadrziDioEmaila(...) \|\| JeCestaLozinka(...) \|\| SadrziDatum(...))` |
| 3 | `return Jacina.Slaba;` |
| 4 | `int cifre = 0, velika = 0, mala = 0, specijalni = 0; var imaSlabObrazac = false; int i = 0` |
| 5 | `i < bezRazmaka.Length` (uslov petlje) |
| 6 | `var znak = bezRazmaka[i]; if (char.IsDigit(znak))` |
| 7 | `cifre++` |
| 8 | `else if (char.IsUpper(znak))` |
| 9 | `velika++` |
| 10 | `else if (char.IsLower(znak))` |
| 11 | `mala++` |
| 12 | `else specijalni++` |
| 13 | `if (i >= 2)` |
| 14 | `var prvi = ...; var drugi = ...; var istiZnakovi = ...; var rastuciNiz = ...; if (istiZnakovi \|\| rastuciNiz)` |
| 15 | `imaSlabObrazac = true` |
| 16 | `i++` (povratak na čvor 5) |
| 17 | `var bodovi = 0; if (bezRazmaka.Length >= MinimalnaDuzina)` |
| 18 | `bodovi++` |
| 19 | `if (bezRazmaka.Length >= DuzinaZaDodatniBod)` |
| 20 | `bodovi++` |
| 21 | `if (cifre > 0)` |
| 22 | `bodovi++` |
| 23 | `if (velika > 0 && mala > 0)` |
| 24 | `bodovi++` |
| 25 | `if (specijalni > 0)` |
| 26 | `bodovi++` |
| 27 | `if (imaSlabObrazac)` |
| 28 | `bodovi--` |
| 29 | `if (bodovi >= BodoviZaJaku)` |
| 30 | `return Jacina.Jaka;` |
| 31 | `bodovi >= MinimalniBodoviZaSrednju ? ... : ...` |
| 32 | `return Jacina.Srednja` |
| 33 | `return Jacina.Slaba` |
| KRAJ | izlaz iz metode |

* **Screenshot IDE Code Metrics alata:**
  ![Code Metrics](dodatak-izvjestaju/Emina_Vatric/code-metrics-baseline.png)
* **Raspisane putanje u kontrolnom grafu** (`[...]×n` znači n prolaza kroz petlju tom granom):

| Putanja | Ulaz | Čvorovi |
| :--- | :--- | :--- |
| P1 | `Password` | 1→2→3→K |
| P2 | `7` | 1→2→4→[5→6→7→13→16]→5→17→19→21→22→23→25→27→29→31→33→K |
| P3 | `A` | 1→2→4→[5→6→8→9→13→16]→5→17→19→21→23→25→27→29→31→33→K |
| P4 | `a` | 1→2→4→[5→6→8→10→11→13→16]→5→17→19→21→23→25→27→29→31→33→K |
| P5 | `!` | 1→2→4→[5→6→8→10→12→13→16]→5→17→19→21→23→25→26→27→29→31→33→K |
| P6 | `77` | 1→2→4→[5→6→7→13→16]×2→5→17→19→21→22→23→25→27→29→31→33→K |
| P7 | `!!` | 1→2→4→[5→6→8→10→12→13→16]×2→5→17→19→21→23→25→26→27→29→31→33→K |
| P8 | `759` | 1→2→4→[5→6→7→13→16]×2→[5→6→7→13→14→16]→5→17→19→21→22→23→25→27→29→31→33→K |
| P9 | `777` | 1→2→4→[5→6→7→13→16]×2→[5→6→7→13→14→15→16]→5→17→19→21→22→23→25→27→28→29→31→33→K |
| P10 | `7777` | 1→2→4→[5→6→7→13→16]×2→[5→6→7→13→14→15→16]×2→5→17→19→21→22→23→25→27→28→29→31→33→K |
| P11 | `abc` | 1→2→4→[5→6→8→10→11→13→16]×2→[5→6→8→10→11→13→14→15→16]→5→17→19→21→23→25→27→28→29→31→33→K |
| P12 | `7!` | 1→2→4→[5→6→7→13→16]→[5→6→8→10→12→13→16]→5→17→19→21→22→23→25→26→27→29→31→32→K |
| P13 | `75931864` | 1→2→4→[5→6→7→13→16]×2→[5→6→7→13→14→16]×6→5→17→18→19→21→22→23→25→27→29→31→32→K |
| P14 | `759318642097` | 1→2→4→[5→6→7→13→16]×2→[5→6→7→13→14→16]×10→5→17→18→19→20→21→22→23→25→27→29→31→32→K |
| P15 | `Ab` | 1→2→4→[5→6→8→9→13→16]→[5→6→8→10→11→13→16]→5→17→19→21→23→24→25→27→29→31→33→K |
| P16 | `Planina1!` | 1→2→4→ … 9 prolaza (sve 4 grane brojanja, 14 = F) … →5→17→18→19→21→22→23→24→25→26→27→29→30→K |

K označava završni čvor KRAJ.
Putanja sa 0 prolaza kroz petlju (4→5→17) nije izvodljiva: `ThrowIfNullOrWhiteSpace` garantuje da nakon uklanjanja razmaka ostaje barem jedan znak.

### 1.3. Diskusija kvaliteta koda
**Kratka analiza (maksimalno 3 rečenice):** V(G) = 16 (Code Metrics pokazuje 22 jer broji i operatore && i ||) znači da je za bazni skup potrebno 16 testova, pa je metoda teža za testiranje od preporučene granice 10. MI je 46, što je još u zelenoj zoni, ali je znatno niži od originalnih 67 jer je metoda duža i ima više operatora. Složenost dolazi uglavnom iz niza nezavisnih if provjera bodovanja i grananja unutar petlje kroz znakove.

---

## 2. White-box testiranje

**Git commit hash sa implementiranim testovima:** `0ba195e`

### 2.1. Primijenjene tehnike i pokrivenost (Code Coverage)

| Tehnika testiranja | Primjenjiva? (Da/Ne) | Obrazloženje (ako nije primjenjiva) | Naziv unit test metoda u kodu |
| :--- | :---: | :--- | :---: |
| **Statement coverage** | Da | / | `TC01, TC11, TC16, TC18` |
| **Branch (Decision) coverage** | Da | / | `TC01, TC04–TC07, TC10, TC11, TC15–TC18` |
| **Condition coverage** | Da | Složeni uslovi u odlukama 2, 14 i 23 | `TC01–TC04, TC19–TC27` |
| **MCDC coverage** | Da | Parovi: odluka 2: TC04–TC01/TC02/TC03; odluka 14: TC19–TC20, TC19–TC21, TC22–TC23, TC22–TC24; odluka 23: TC25–TC26, TC25–TC27 | `TC01–TC04, TC19–TC27` |
| **Loop coverage** | Da | 0 prolaza nije moguće (prazna lozinka baca izuzetak), a petlja nema fiksan maksimum, pa se n−1, n, n+1 ne testiraju | `TC04 (1), TC08 (2), TC18 (m = 9)` |
| **Data flow coverage** | Da | All-uses za `cifre`, `imaSlabObrazac` i `bodovi` | `TC04, TC05, TC08, TC11, TC15, TC16, TC28` |
| **Path coverage** | Da (bazni skup) | Puna pokrivenost nije moguća zbog neograničenog broja puteva kroz petlju; testiran je bazni skup od V(G) = 16 puteva | `TC01, TC04–TC18` |

### 2.2. Dizajnirani testni slučajevi (Pregled)

| ID testa | Naziv unit test metode u kodu | Ulazni parametri | Očekivani izlaz / ponašanje | Koju granu / putanju pokriva (čvorovi sa CFG-a) |
| :--- | :--- | :--- | :--- | :--- |
| **TC-01** | `TC01_CestaLozinka_RanoVracaSlaba` | `"Password"` | `Slaba` | P1 |
| **TC-02** | `TC02_LozinkaSaDijelomEmaila_RanoVracaSlaba` | `"Amina7", "amina@gmail.com"` | `Slaba` | 1→2→3→K (A = T) |
| **TC-03** | `TC03_LozinkaSaDatumom_RanoVracaSlaba` | `"Kuca!15.03.1998"` | `Slaba` | 1→2→3→K (C = T) |
| **TC-04** | `TC04_JednaCifra_VracaSlaba` | `"7"` | `Slaba` | P2 |
| **TC-05** | `TC05_JednoVelikoSlovo_VracaSlaba` | `"A"` | `Slaba` | P3 |
| **TC-06** | `TC06_JednoMaloSlovo_VracaSlaba` | `"a"` | `Slaba` | P4 |
| **TC-07** | `TC07_JedanSpecijalniZnak_VracaSlaba` | `"!"` | `Slaba` | P5 |
| **TC-08** | `TC08_DvijeCifre_VracaSlaba` | `"77"` | `Slaba` | P6 |
| **TC-09** | `TC09_DvaSpecijalnaZnaka_VracaSlaba` | `"!!"` | `Slaba` | P7 |
| **TC-10** | `TC10_TriRazliciteCifre_NemaKazne` | `"759"` | `Slaba` | P8 |
| **TC-11** | `TC11_TriIstaZnaka_DobijaKaznu` | `"777"` | `Slaba` | P9 |
| **TC-12** | `TC12_CetiriIstaZnaka_KaznaSeDajeJednom` | `"7777"` | `Slaba` | P10 |
| **TC-13** | `TC13_RastuciNizSlova_DobijaKaznu` | `"abc"` | `Slaba` | P11 |
| **TC-14** | `TC14_CifraISpecijalniZnak_VracaSrednja` | `"7!"` | `Srednja` | P12 |
| **TC-15** | `TC15_OsamCifara_DobijaBodZaDuzinu` | `"75931864"` | `Srednja` | P13 |
| **TC-16** | `TC16_DvanaestCifara_DobijaDodatniBodZaDuzinu` | `"759318642097"` | `Srednja` | P14 |
| **TC-17** | `TC17_VelikoIMaloSlovo_DobijaBod` | `"Ab"` | `Slaba` | P15 |
| **TC-18** | `TC18_TipicnaJakaLozinka_VracaJaka` | `"Planina1!"` | `Jaka` | P16 |
| **TC-19** | `TC19_TriIstaZnakaUSrednjoj_SpustaNaSlaba` | `"Xy777"` | `Slaba` | 14 = T (isti znakovi) |
| **TC-20** | `TC20_DvaIstaPaDrugiZnak_NemaKazne` | `"Xy776"` | `Srednja` | 14 = F (drugi == znak = F) |
| **TC-21** | `TC21_PrviZnakRazlicit_NemaKazne` | `"Xy577"` | `Srednja` | 14 = F (prvi == drugi = F) |
| **TC-22** | `TC22_RastuciNizUSrednjoj_SpustaNaSlaba` | `"Xy7abc"` | `Slaba` | 14 = T (rastući niz) |
| **TC-23** | `TC23_NizPrekinutTrecimZnakom_NemaKazne` | `"Xy7abd"` | `Srednja` | 14 = F (znak == drugi + 1 = F) |
| **TC-24** | `TC24_NizPrekinutDrugimZnakom_NemaKazne` | `"Xy7acd"` | `Srednja` | 14 = F (drugi == prvi + 1 = F) |
| **TC-25** | `TC25_VelikoIMaloSlovoICifra_VracaSrednja` | `"Kv7"` | `Srednja` | 23 = T |
| **TC-26** | `TC26_SamoVelikaSlovaICifra_NemaBodaZaSlova` | `"KV7"` | `Slaba` | 23 = F (mala > 0 = F) |
| **TC-27** | `TC27_SamoMalaSlovaICifra_NemaBodaZaSlova` | `"kv7"` | `Slaba` | 23 = F (velika > 0 = F) |
| **TC-28** | `TC28_KaznaSpustaJakuNaSrednju` | `"Planin1!aaa"` | `Srednja` | DU par bodovi (28, 29) |

Data flow (all-uses), najvažniji DU parovi:

| Varijabla | DU par (def, use) | Test |
| :--- | :--- | :--- |
| `cifre` | (4, 21→23) | TC05 |
| `cifre` | (7, 21→22) | TC04 |
| `cifre` | (7, 7) | TC08 |
| `imaSlabObrazac` | (4, 27→29) | TC04 |
| `imaSlabObrazac` | (15, 27→28) | TC11 |
| `bodovi` | (17, 29/31) bez ijednog boda | TC05 |
| `bodovi` | (17, 18) | TC15 |
| `bodovi` | (18, 20) | TC16 |
| `bodovi` | (28, 29) kazna mijenja ishod | TC28 |

### 2.3. Dokaz izvršavanja i pokrivenosti
![Testovi](dodatak-izvjestaju/Emina_Vatric/testovi-passed.png)
![Pokrivenost](dodatak-izvjestaju/Emina_Vatric/pokrivenost.png)
![Pokrivenost koda metode](dodatak-izvjestaju/Emina_Vatric/pokrivenost-kod.png)

---

## 3. Code Tuning (Optimizacija performansi)

**Alat korišten za mjerenje:** `Stopwatch i GC.GetTotalAllocatedBytes, 5 serija po 100.000 poziva, medijan, Release; lozinka od 27 znakova`

### 3.1. Pregled primijenjenih tehnika i rezultata mjerenja

| Faza / Tehnika tuninga | Git Commit Hash | Opis izmjene (1 rečenica) | Vrijeme izvršavanja ($\mu s$) | Alocirana memorija (B) | McCabe ($V(G)$) | Indeks održavanja (MI) |
| :--- | :---: | :--- | :---: | :---: | :---: | :---: |
| **0. Baseline (prije tuninga)** | `0078405` | Početno stanje metode | `1,141` | `960` | `22` | `46` |
| **1. Lazy evaluacija** | `80e4566` | `Procijeni2: UkloniRazmake se poziva samo kad lozinka ima razmak.` | `0,818` | `488` | `23` | `46` |
| **2. Uređivanje testova po frekvenciji** | `4950e82` | `Procijeni3: mala slova se provjeravaju prva, cifre poslije slova.` | `0,883` | `488` | `23` | `46` |
| **3. Lookup tabela** | `ed7ba75` | `Procijeni4: jačina se čita iz niza po broju bodova umjesto if i ?: provjera.` | `0,886` | `488` | `21` | `46` |

Vrijeme je medijan tri pokretanja mjernog testa (svako pokretanje je medijan od 5 serija po 100.000 poziva). Rezultati po pokretanjima:

| Verzija | 1. pokretanje (µs) | 2. pokretanje (µs) | 3. pokretanje (µs) | Medijan (µs) | Memorija (B) |
| :--- | :---: | :---: | :---: | :---: | :---: |
| `Procijeni` | 1,195 | 1,141 | 1,071 | **1,141** | 960 |
| `Procijeni2` | 0,818 | 0,818 | 0,789 | **0,818** | 488 |
| `Procijeni3` | 0,895 | 0,878 | 0,883 | **0,883** | 488 |
| `Procijeni4` | 0,801 | 0,974 | 0,886 | **0,886** | 488 |

Puni ispis mjerenja: [mjerenje.txt](dodatak-izvjestaju/Emina_Vatric/mjerenje.txt)

McCabe i MI su očitani iz Code Metrics alata (Visual Studio) za svaku verziju. Nova pomoćna metoda `SadrziRazmak` iz Procijeni2 ima CC 3 i MI 84.

![Code Metrics tuning](dodatak-izvjestaju/Emina_Vatric/code-metrics-tuning.png)

Sve četiri verzije prolaze istih 28 white-box testova (112 izvršavanja), što pokazuje da tuning nije promijenio ponašanje metode:

![Testovi nad svim verzijama](dodatak-izvjestaju/Emina_Vatric/testovi-verzije.png)

### 3.2. Diskusija (Performanse vs. Kvalitet koda)
**Git commit hash sa implementiranim promjenama:** `ed7ba75`
**Kratka analiza (maksimalno 4 rečenice):** Najveći efekat dala je lazy evaluacija: Procijeni2 je brža za oko 28 % (1,141 → 0,818 µs) i alocira 49 % manje memorije (960 → 488 B), jer se za lozinku bez razmaka više ne pravi novi niz i string, a cijena je CC veći za 1 zbog novog `?:` i nova pomoćna metoda `SadrziRazmak`. Uređivanje testova po frekvenciji (Procijeni3) i lookup tabela (Procijeni4) nisu donijeli mjerljivo ubrzanje, jer su razlike u odnosu na Procijeni2 unutar varijacije između pokretanja (Procijeni4 od 0,801 do 0,974 µs), a petlja kroz 27 znakova čini mali dio vremena u odnosu na regularne izraze u `SadrziDatum` i LINQ u `JeCestaLozinka`. Lookup tabela je ipak smanjila CC sa 23 na 21 jer je uklonila `if` i `?:` na kraju metode, pa je Procijeni4 po složenosti bolja i od baseline-a (22). MI je u svim verzijama ostao 46, jer se dužina metode i broj operatora gotovo nisu promijenili, pa tuning nije pogoršao održivost koda.

---

## 4. Refaktoring

**Finalni Git commit hash (nakon refaktoringa):** `70c3b59`

### 4.1. Pregled refaktoring koraka po checklisti

| Redni br. | Naziv refaktoring tehnike | Stavka iz checkliste (Predavanje 8-1) | Kratki opis promjene u kodu |
| :---: | :--- | :--- | :--- |
| **1.** | Extract Method | Stavka 21 – Extract a routine | Petlja kroz znakove izdvojena u `AnalizirajZnakove` |
| **2.** | Extract Method | Stavka 21 – Extract a routine | Bodovanje izdvojeno u `IzracunajBodove` |
| **3.** | Boolean funkcija | Stavka 15 – Move a complex boolean expression into a well-named boolean function | Uslov obrasca premješten u `JeSlabObrazac` |
| **4.** | Boolean funkcija | Stavka 15 – Move a complex boolean expression into a well-named boolean function | Rana provjera (email \|\| česta \|\| datum) premještena u `JeOcitoSlaba` |
| **5.** | Imenovana konstanta | Stavka 1 – Replace a magic number with a named constant | `i >= 2` zamijenjeno sa `i >= DuzinaObrasca - 1` |
| **6.** | Podaci u strukturu | Stavka 8 – Convert a data primitive to a class | Četiri brojača i zastavica grupisani u `SastavLozinke` |

### 4.2. Poređenje metrika (Poslije tuninga vs. Poslije refaktoringa)

| Metrika (Code Metrics) | Poslije Code Tuninga (Faza 3) | Poslije Refaktoringa (Faza 4) | Promjena ($\Delta$) |
| :--- | :---: | :---: | :---: |
| **Ciklomatska kompleksnost ($V(G)$)** | `21` | `3` | `−18` |
| **Broj linija koda (LOC)** | `24` | `4` | `−20` |
| **Indeks održavanja (MI)** | `46` | `73` | `+27` |

Vrijednosti se odnose na metodu `Procijeni4` (LOC = Lines of Executable Code). Složenost je izdvajanjem preraspoređena na nove pomoćne metode:

| Pomoćna metoda | CC | MI | LOC |
| :--- | :---: | :---: | :---: |
| `JeOcitoSlaba` | 3 | 89 | 1 |
| `IzracunajBodove` | 8 | 62 | 9 |
| `AnalizirajZnakove` | 7 | 62 | 8 |
| `JeSlabObrazac` | 4 | 87 | 1 |

Zbir CC svih pet metoda je 3 + 3 + 8 + 7 + 4 = 25, odnosno 4 više nego prije refaktoringa (21), jer svaka nova metoda u formuli dobija svoju početnu jedinicu. Sve verzije i dalje prolaze istih 28 white-box testova (1455 testova ukupno, 0 palih).

![Code Metrics refaktoring](dodatak-izvjestaju/Emina_Vatric/code-metrics-refaktoring.png)

### 4.3. Zaključak o refaktoringu
**Kratka analiza (maksimalno 3 rečenice):** Refaktoring je smanjio CC metode `Procijeni4` sa 21 na 3 i broj izvršnih linija sa 24 na 4, a MI je porastao sa 46 na 73, jer metoda sada samo poziva dobro imenovane pomoćne metode (`JeOcitoSlaba`, `IzracunajBodove`), a lookup tabela i lazy evaluacija iz tuninga su zadržane. Logika nije nestala nego je raspoređena: ukupni CC je 25 umjesto 21, ali nijedna metoda nema CC veći od 8, pa je svaka ispod preporučene granice 10 i lakša za čitanje, testiranje i izmjenu. Ponašanje je ostalo isto, što potvrđuju svi white-box testovi nad verzijom 4.