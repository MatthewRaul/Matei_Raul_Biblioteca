## 1. Întrebarea

5. La ce volum devine gRPC mai rapid decât REST + JSON? · Măsura: timpul (ms) și octeții transferați.

- Datele: carti_10000.csv (primele 10, 100, 1.000 și 10.000 de cărți).
- C1 (referința): REST + JSON, endpoint `GET /api/bench/carti?n=`.
- C2: gRPC unar, `Carti.GetCarti` (toate cărțile într-un singur mesaj).
- C3: gRPC cu server streaming, `Carti.StreamCarti` (câte un mesaj pentru fiecare carte).
- Singurul aspect care diferă: modul de transport și serializare. Datele, serverul și clientul sunt aceleași.
- Metoda: o rulare de încălzire, apoi 20 de repetări pentru fiecare configurație și volum; se raportează mediana. Timpul include deserializarea în client. Octeții sunt cei ai conținutului (corpul JSON, respectiv mesajele Protobuf + 5 octeți de încadrare gRPC pe mesaj), fără antetele HTTP.

## 2. Rezultatele

Copiați aici cifrele afișate de program.

|Configurația|Rezultate|
|-|-|
|C1|10: 0,15 ms / 2.138 B · 100: 0,31 ms / 21.557 B · 1.000: 2,09 ms / 216.579 B · 10.000: 22,25 ms / 2.183.359 B|
|C2|10: 0,16 ms / 1.335 B · 100: 0,26 ms / 13.511 B · 1.000: 1,61 ms / 136.088 B · 10.000: 16,24 ms / 1.379.275 B|
|C3|10: 0,13 ms / 1.355 B · 100: 0,30 ms / 13.737 B · 1.000: 1,97 ms / 138.367 B · 10.000: 19,68 ms / 1.401.418 B|

Programul (opțiunea 4 din Biblioteca.Client) afișează:

| Volum | C1 REST + JSON | C2 gRPC unar | C3 gRPC streaming |
|-|-|-|-|
| 10 | 0,15 ms · 2.138 B | 0,16 ms · 1.335 B | 0,13 ms · 1.355 B |
| 100 | 0,31 ms · 21.557 B | 0,26 ms · 13.511 B | 0,30 ms · 13.737 B |
| 1.000 | 2,09 ms · 216.579 B | 1,61 ms · 136.088 B | 1,97 ms · 138.367 B |
| 10.000 | 22,25 ms · 2.183.359 B | 16,24 ms · 1.379.275 B | 19,68 ms · 1.401.418 B |

Răspunsul la întrebare: la 10 cărți cele trei variante sunt la egalitate (diferențe de câteva sutimi de milisecundă, în limita zgomotului). De la aproximativ 100 de cărți gRPC devine mai rapid decât REST + JSON (C2 cu ~16% mai rapid), iar de la 1.000 de cărți avantajul e clar și constant: ~23% la 1.000 și ~27% la 10.000. La octeți, gRPC trimite cu ~37% mai puțin la orice volum, pentru că Protobuf nu repetă numele câmpurilor la fiecare carte.

## 3. Concluzia și implementarea

* Configurația aleasă: C2 (gRPC unar) · de ce: este cea mai rapidă de la 100 de cărți în sus, cu cei mai puțini octeți (~37% mai puțin decât JSON). C3 (streaming) are aceeași mărime aproape, dar e mai lent decât C2, pentru că fiecare carte este un mesaj separat cu propria încadrare; streaming-ul merită doar când clientul trebuie să înceapă procesarea înainte să sosească toate datele. Sub 100 de cărți REST + JSON rămâne o alegere la fel de bună.
* Unde este implementată în aplicație: în clientul de consolă Biblioteca.Client, opțiunea „5 Volum ales”: utilizatorul introduce numărul de cărți (1–10.000), iar clientul afișează timpul și octeții pentru C1, C2 și C3 și configurația cea mai rapidă. Fișiere: `Biblioteca/Protos/carti.proto`, `Biblioteca.Client/Protos/carti.proto`, `Biblioteca/Services/CartiCsv.cs`, `Biblioteca/Services/CartiGrpcService.cs`, `Biblioteca/Program.cs` (endpoint-ul REST `/api/bench/carti` și maparea serviciului gRPC), `Biblioteca/Data/carti_10000.csv`, `Biblioteca.Client/Program.cs` (funcțiile `Benchmark`, `VolumAles`, `Masoara`).

## 4. Folosirea AI

* Instrumente folosite: Claude (Anthropic)
* La ce pași: explicarea conceptelor (REST/JSON, gRPC/Protobuf, unar vs. streaming), propunerea configurațiilor C2 și C3, scrierea codului de măsurare și a opțiunii din client, interpretarea rezultatelor și structurarea raportului. Codul a fost adăugat, compilat și rulat de mine, iar cifrele sunt cele obținute pe calculatorul meu.