# Plan: tryby gry (Debug, Singleplayer, Multiplayer)

## Tryby z menu głównego

| Tryb | Na czym polega |
|---|---|
| **Debug game** | Zostaje jak dziś: panel Debug, testowi przeciwnicy, SPACJA – walka, R – reset, bez limitu czasu. Po każdym etapie musi działać tak samo. |
| **Singleplayer** | Solo na bota jak Tocker's Trials z TFT: **3 szanse** (każda przegrana runda zabiera jedną), bot nie ma życia. Etapy 3/5/5/5/5/5/3 rund: etap 1 – pionki; w etapach 2–6 rundy z botem, ostatnia runda to **szef etapu** (mocniejszy skład, łup 2 składniki); 7-3 to **finał** – wygrana kończy grę zwycięstwem, przegrany finał trzeba powtórzyć. Bot nie gra sam: w każdym etapie dostaje gotowy, dobry skład (otwarcie) rosnący z rundą i etapem – gracz musi się dostosować. Postacie bota nie biorą nic ze wspólnej puli. Planowanie bez limitu czasu – walkę startuje SPACJA; skład bota widoczny od początku rundy. |
| **Multiplayer** | 2–4 ludzi przez sieć (wolne miejsca mogą zająć boty), wspólna pula, zasady jak w TFT. |

**Panel etapu (na prawo od numeru etapu):** ikona rywala; w Singleplayerze pod nią „SZEF”/„FINAŁ”, po najechaniu skład, liczba postaci, rodzaj rundy i Twoje szanse. W Multiplayerze ikony graczy z paskami życia. W Multiplayerze są tam wszyscy gracze – kliknięcie w gracza przenosi na podgląd jego planszy (co buduje, co planuje).

**Multiplayer – rywal w rundzie:** w planowaniu nie widać, z kim zagrasz. Dopiero na starcie walki pojawia się plansza przeciwnika i napis „Walczysz z: …”.

Wszystkie tryby stoją na jednym rdzeniu gry i różnią się tylko ustawieniami meczu oraz tym, kto steruje graczem (człowiek, bot, sieć).

## Pula postaci

3★ wymaga 9 kopii, więc każdy koszt ma co najmniej 9 kopii plus zapas na to, co trzymają przeciwnicy.

| Koszt | Debug (dziś) | Multiplayer (4) | Singleplayer (1 na 1) |
|---|---|---|---|
| 1 | 30 | 30 | 22 |
| 2 | 25 | 25 | 18 |
| 3 | 18 | 18 | 15 |
| 4 | 10 | 12 | 11 |
| 5 | 9 | 10 | 10 |

Liczby wyjściowe – do dostrojenia symulacją (etap 6).

## Etapy

### 1. Wspólny rdzeń (rozgrywka bez zmian)
- Stan gracza (złoto, poziom, PD, życie, seria, ekwipunek) w osobnej klasie `StanGracza`; `Gra` to mecz z listą graczy.
- `UstawieniaMeczu`: tryb, liczba graczy, zegar planowania, rozmiar puli, ostatni etap.
- Jeden generator losowości z ziarnem (`Los`) zamiast `Random`.
- Skład gracza jako dane (`SkladGracza`: postać, gwiazdki, przedmioty, pole) – zapis i odtworzenie planszy.
- Gotowe, gdy Debug game działa 1:1 jak wcześniej.

### 2. Zasady pojedynku (Singleplayer)
- Ty i bot w jednym meczu, wspólna pula (tabela wyżej).
- Zegar planowania (~30 s), pasek życia obu stron, numer etapu.
- Rundy PvP z botem, rundy PvE wspólne; obrażenia po przegranej: podstawa za etap + żywe jednostki wroga.
- Etap 7 jako finał, ekran wygranej/przegranej, powrót do menu; podgląd planszy bota.

### 3. Otwarcia bota
- Gotowy skład na każdy etap (2–7), np. Impreza do rana, Wszyscy do RWSS, Sala wykładowa, Kujoni z matmy, Dziekanat i serce wydziału, Finał: specjaliści.
- W rundzie: postaci = etap + 2 (od rundy 4 jedna więcej); tanie postacie szybciej dostają gwiazdki, od etapu 4 główni dostają polecane przedmioty.
- Ustawienie: wręcz z przodu od środka, dystans w tylnych rogach. Bot bez sklepu – nie zabiera postaci z puli.
- Do dopracowania: balans składów symulacją (czy da się je pokonać, czy mecz dochodzi do etapów 5–7), poziomy trudności.

### 4. Multiplayer: lobby i połączenie
- Netcode for GameObjects + Unity Lobby (pokoje, kody) + Unity Relay.
- Utwórz pokój, dołącz kodem, gotowość, „uzupełnij botami”, start. Host jest autorytetem.

### 5. Multiplayer: planowanie i walki
- Zasady jak w TFT, ale **bez karuzeli i bez ulepszeń (augmentów)**: 2–4 graczy po 100 życia, gra do ostatniego żywego, miejsca 1–4.
- Etap 1: 3 rundy z pionkami. Etapy 2+: 6 rund – x-1 do x-5 walki z graczami, x-6 pionki z łupem (złote kule); od etapu 7 same walki z graczami.
- „Stypendium socjalne” zamiast przewagi na karuzeli: po rundzie z pionkami gracz z najmniejszym życiem dostaje dodatkowy składnik albo złoto.
- Obrażenia: 2 / 5 / 8 / 10 / 12 / 17 (etapy 2–7) + 1 za każdą żywą jednostkę rywala.
- Losowanie rywala: bez powtórki z ostatnim rywalem; nieparzysta liczba graczy – walka z duchem (kopia składu innego gracza, duch nie traci życia); przy 3 graczach najzdrowszy dostaje ducha.
- Klient wysyła tylko akcje (kup, sprzedaj, PD, odśwież, przedmiot); gospodarz sprawdza i wykonuje. Sklep losuje gospodarz ze wspólnej puli.
- Wspólny zegar planowania 30 s. Rywal ukryty w planowaniu; na starcie walki jego plansza i napis „Walczysz z: …”.
- Panel etapu: ikony wszystkich graczy z paskami życia; klik – podgląd planszy gracza. Rozłączony gracz zostaje jako duch ostatniej planszy.

### 6. Balans i treść
- Symulacje pojedynków i meczów 4-osobowych, w tym jak często wychodzą 3★ czwórek i piątek.
- Przed meczami na 6 graczy: 8–10 nowych postaci, głównie 3- i 4-kosztowych.

Kolejność: 1 → 2 → 3 daje gotowy Singleplayer bez sieci, 4 → 5 dodaje Multiplayer, 6 to szlifowanie.
