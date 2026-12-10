## 1. Întrebarea

* **Întrebarea aleasă (2):** De la câte evaluări recomandările personale bat regula „cele mai populare”?
* **Setul de date:** `book-ratings.csv` (cu 6.599 de evaluări, 300 de cititori unici, 18–26 evaluări/cititor, scoruri de la 1 la 5).
* **Protocol de evaluare:** `MLContext(seed: 1)`, împărțire `TrainTestSplit(testFraction: 0.2)` (80% antrenare / 20% testare), antrenor `MatrixFactorization` (`NumberOfIterations = 50`, `ApproximationRank = 64`), top `K = 5` recomandări excluzând cărțile deja evaluate în setul de antrenare.
* **Măsura numerică (`Precision@5`):** pentru fiecare cititor cu cărți relevante în setul de test (`Rating >= 4`), `Precision@5` reprezintă fracția din cele 5 cărți recomandate care se regăsesc printre cărțile relevante din test, mediată pe cititorii evaluați.

## 2. Rezultatele

Copiați aici cifrele afișate de program.

|Configurația|Rezultate|
|-|-|
|C1|Regula R1 („Cele mai populare”): `Precision@5 = 9,88%` (`0,0988`)|
|C2|`MatrixFactorization` pentru cititori cu `>= 20` evaluări, altfel R1: `Precision@5 = 27,49%` (`0,2749`)|
|C3|`MatrixFactorization` pentru cititori cu `>= 23` evaluări, altfel R1: `Precision@5 = 20,58%` (`0,2058`)|

## 3. Concluzia și implementarea

* **Configurația aleasă:** **C2 (`MatrixFactorization` pentru cititori cu `>= 20` evaluări, altfel R1)** · **de ce:** pe `book-ratings.csv`, recomandările personale (`MatrixFactorization`) depășesc regula „cele mai populare” (R1, `9,88%`) încă de la pragul de **cel puțin 20 de evaluări per cititor**, atingând **`27,49%` `Precision@5`**. La **C3** (`>= 23` evaluări), precizia scade la **`20,58%`** deoarece cititorii cu 20–22 de evaluări — care au deja suficient istoric pentru predicții personalizate bune — sunt redirecționați către regula nepersonalizată R1.
* **Unde este implementată în aplicație:** experimentul de evaluare este în `Biblioteca.ML.Training/Program.cs`, iar logica de aplicare a pragului pe cititor este în `Program.cs`, iar `RecommendationDto` este în `Models/`

## 4. Folosirea AI

* **Instrumente folosite:** Gemini 4
* **La ce pași:** înțelegerea logicii pragului de evaluări pe cititor, testarea și corectarea codului pentru configurațiile C1, C2 și C3, precum și ajutor la redactarea și formatarea raportului