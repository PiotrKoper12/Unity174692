# Lektor – kwestie do nagrania

Każdy plik można nagrać w kilku wersjach (`Lektor_Wygrana_1.mp3`, `Lektor_Wygrana_2.mp3`, …) – gra wylosuje jedną. Brak pliku = cisza w tym momencie. Pliki trafią do `Assets/Resources/Lektor/` (cisza na początku i końcu jest przycinana automatycznie).

## 1. Menu i wejście do gry
| Plik | Kiedy | Tekst |
|---|---|---|
| `Lektor_Powitanie` | uruchomienie gry, ekran główny | „Witaj w WMiI Fight Tactics!” / „Witamy na Wydziale Matematyki i Informatyki!” |
| `Lektor_Wybor_Single` | klik „Singleplayer” | „Solo przeciwko komisji egzaminacyjnej. Powodzenia!” |
| `Lektor_Wybor_Multi` | klik „Multiplayer” | „Szukamy kolegów z roku…” |
| `Lektor_Pozegnanie` | klik „Wyjście” | „Do zobaczenia na zajęciach!” |

## 2. Start meczu
| Plik | Kiedy | Tekst |
|---|---|---|
| `Lektor_StartMeczu` | pierwsza runda | „Rozpoczynamy rok akademicki! Zbierz swoją drużynę.” |
| `Lektor_Wskazowka` | 1-1, tylko przy pierwszej grze | „Kup postacie w sklepie i przeciągnij je na planszę. Spacja zaczyna walkę.” |

## 3. Każda runda
| Plik | Kiedy | Tekst |
|---|---|---|
| `Lektor_Etap_2` … `Lektor_Etap_7` | początek etapu | „Semestr drugi!” … „Semestr siódmy!” |
| `Lektor_Walka` | start walki | „Do tablicy!” / „Zaczynamy kolokwium!” |
| `Lektor_Wygrana` | wygrana runda | „Zaliczone!” / „Piątka w indeksie!” |
| `Lektor_Przegrana` | przegrana runda | „Niezaliczone…” / „Widzimy się na poprawce.” |
| `Lektor_Remis` | remis | „Remis… obaj na poprawkę.” |
| `Lektor_SeriaWygranych` | 3+ wygrane z rzędu | „Jesteś na fali!” / „Stypendium naukowe!” |
| `Lektor_SeriaPrzegranych` | 3+ przegrane z rzędu | „Może czas na korepetycje?” |

## 4. Drużyna, ekonomia i przedmioty
| Plik | Kiedy | Tekst |
|---|---|---|
| `Lektor_Poziom` | awans poziomu | „Awans na kolejny rok!” |
| `Lektor_Gwiazdka2` | połączenie w 2★ | „Awans na doktora!” |
| `Lektor_Gwiazdka3` | połączenie w 3★ | „Profesor zwyczajny!” |
| `Lektor_Przedmiot` | złożenie gotowego przedmiotu | „Nowy sprzęt w plecaku!” |
| `Lektor_Cecha` | pierwszy raz najwyższy próg cechy | „Pełny skład koła naukowego!” |
| `Lektor_Bogaty` | 50+ złota | „Stypendium na koncie!” |

## 5. Singleplayer
| Plik | Kiedy | Tekst |
|---|---|---|
| `Lektor_Rozgrzewka` | etap 1 (pionki) | „Na rozgrzewkę: zajęcia wyrównawcze.” |
| `Lektor_Szef` | runda x-5 | „Egzamin u dziekana!” |
| `Lektor_SzefPokonany` | wygrana z szefem | „Egzamin zdany!” |
| `Lektor_Szanse2` | zostały 2 szanse | „Pierwsza poprawka wykorzystana.” |
| `Lektor_Szanse1` | została 1 szansa | „Uwaga, ostatnia poprawka!” |
| `Lektor_Final` | runda 7-3 | „Obrona pracy dyplomowej!” |
| `Lektor_FinalPowtorka` | przegrany finał | „Obrona nieudana… spróbuj jeszcze raz!” |
| `Lektor_Zwyciestwo` | wygrany mecz | „Dyplom w kieszeni! Zwycięstwo!” |
| `Lektor_Porazka` | przegrany mecz | „Skreślony z listy studentów.” |

## 6. Multiplayer
| Plik | Kiedy | Tekst |
|---|---|---|
| `Lektor_GraczDolaczyl` | ktoś wszedł do pokoju | „Nowy student na roku!” |
| `Lektor_Gotowi` | start meczu | „Wszyscy obecni? Zaczynamy!” |
| `Lektor_Rywal` | ujawnienie rywala na starcie walki | „Poznaj swojego rywala!” (imię napisem na ekranie) |
| `Lektor_Duch` | walka z duchem | „Walczysz z duchem studenta!” |
| `Lektor_KtosOdpadl` | inny gracz odpadł | „Jeden student mniej na roku!” |
| `Lektor_Finalowa2` | zostało 2 graczy | „Wielki finał! Zostało was dwoje.” |
| `Lektor_MaloZycia` | życie poniżej 20 | „Uwaga, grozi ci skreślenie!” |
| `Lektor_Odpadles` | odpadłeś | „Koniec studiów…” |
| `Lektor_Miejsce2` / `3` / `4` | koniec meczu | „Drugie miejsce, prawie dyplom!” / „Brąz, nieźle!” / „Czwarte miejsce, zaliczone na trójkę.” |
| `Lektor_Prymus` | 1. miejsce | „Prymus roku! Zwycięstwo!” |
| `Lektor_Rozlaczony` | gracz się rozłączył | „Ktoś opuścił zajęcia.” |
