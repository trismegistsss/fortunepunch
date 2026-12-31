using System.Collections.Generic;

namespace com.Modules.LocalizationModule
{
    /// <summary>
    /// Все тексты интерфейса на семи языках: английский, украинский, немецкий, французский, итальянский, испанский, польский.
    /// Ключ - английский текст (так же, как он написан в коде или в префабе окна), поэтому для английского ничего не меняется,
    /// а любой текст, которого нет в таблице, просто остаётся как есть.
    ///
    /// Get(текст) отвечает из таблицы на языке, выбранном в LocalizationManager. Чтобы добавить или поправить текст,
    /// измените строку в таблице ниже: порядок столбцов en, uk, de, fr, it, es, pl (как LocalizationManager.SupportedCodes).
    /// Тексты с числами - шаблоны string.Format ({0}, {1}); их показывает Format.
    /// </summary>
    public static class UIStrings
    {
        // en, uk, de, fr, it, es, pl
        private static readonly string[][] Table =
        {
            // ----- Кнопки и подписи окон -----
            T("Play", "Грати", "Spielen", "Jouer", "Gioca", "Jugar", "Graj"),
            T("Battle", "Битва", "Kampf", "Combat", "Battaglia", "Batalla", "Bitwa"),
            T("MENU", "МЕНЮ", "MENÜ", "MENU", "MENU", "MENÚ", "MENU"),
            T("HOME", "ГОЛОВНА", "START", "ACCUEIL", "HOME", "INICIO", "START"),
            T("YOU", "ТИ", "DU", "TOI", "TU", "TÚ", "TY"),
            T("OPPONENT", "СУПЕРНИК", "GEGNER", "ADVERSAIRE", "AVVERSARIO", "RIVAL", "RYWAL"),
            T("REMATCH", "РЕВАНШ", "REVANCHE", "REVANCHE", "RIVINCITA", "REVANCHA", "REWANŻ"),
            T("REPLAY", "ЩЕ РАЗ", "NOCHMAL", "REJOUER", "RIGIOCA", "REPETIR", "JESZCZE RAZ"),
            T("RESUME", "ДАЛІ", "WEITER", "REPRENDRE", "RIPRENDI", "SEGUIR", "WZNÓW"),
            T("RATE", "ОЦІНИТИ", "BEWERTEN", "NOTER", "VALUTA", "VALORAR", "OCEŃ"),
            T("OK", "ОК", "OK", "OK", "OK", "OK", "OK"),
            T("INFO", "ІНФО", "INFO", "INFO", "INFO", "INFO", "INFO"),
            T("HOW TO PLAY", "ЯК ГРАТИ", "SPIELANLEITUNG", "COMMENT JOUER", "COME GIOCARE", "CÓMO JUGAR", "JAK GRAĆ"),
            T("MUSIC", "МУЗИКА", "MUSIK", "MUSIQUE", "MUSICA", "MÚSICA", "MUZYKA"),
            T("SOUND", "ЗВУК", "TON", "SON", "SUONO", "SONIDO", "DŹWIĘK"),
            T("VIBRATION", "ВІБРАЦІЯ", "VIBRATION", "VIBRATION", "VIBRAZIONE", "VIBRACIÓN", "WIBRACJE"),
            T("DIFFICULTY", "СКЛАДНІСТЬ", "SCHWIERIGKEIT", "DIFFICULTÉ", "DIFFICOLTÀ", "DIFICULTAD", "POZIOM TRUDNOŚCI"),
            T("LIGHT", "ЛЕГКО", "LEICHT", "FACILE", "FACILE", "FÁCIL", "ŁATWY"),
            T("HARD", "СКЛАДНО", "SCHWER", "DIFFICILE", "DIFFICILE", "DIFÍCIL", "TRUDNY"),
            T("Loading...", "Завантаження...", "Wird geladen...", "Chargement...", "Caricamento...", "Cargando...", "Ładowanie..."),
            T("{0} min", "{0} хв", "{0} Min.", "{0} min", "{0} min", "{0} min", "{0} min"),
            T("Best: {0}", "Рекорд: {0}", "Bestwert: {0}", "Record : {0}", "Record: {0}", "Mejor: {0}", "Rekord: {0}"),
            // ----- Уведомления «зайди в игру» -----
            T("Your rematch is waiting!", "Твій реванш чекає!", "Deine Revanche wartet!", "Ta revanche t'attend !", "La tua rivincita ti aspetta!", "¡Tu revancha te espera!", "Twój rewanż czeka!"),
            T("Come back and beat your record.", "Повертайся і побий свій рекорд.", "Komm zurück und knack deinen Rekord.", "Reviens battre ton record.", "Torna e batti il tuo record.", "Vuelve y supera tu récord.", "Wróć i pobij swój rekord."),
            T("Your score is slipping down the table", "Твій результат сповзає вниз таблиці", "Dein Ergebnis rutscht in der Tabelle ab", "Ton score glisse dans le classement", "Il tuo punteggio scende in classifica", "Tu puntuación baja en la tabla", "Twój wynik spada w tabeli"),
            T("Other players are catching up. Take your place back!", "Інші гравці наздоганяють. Поверни своє місце!", "Andere Spieler holen auf. Hol dir deinen Platz zurück!", "Les autres joueurs te rattrapent. Reprends ta place !", "Gli altri giocatori ti stanno raggiungendo. Riprenditi il tuo posto!", "Los demás jugadores te alcanzan. ¡Recupera tu puesto!", "Inni gracze cię doganiają. Odzyskaj swoje miejsce!"),
            T("We miss you!", "Ми сумуємо за тобою!", "Wir vermissen dich!", "Tu nous manques !", "Ci manchi!", "¡Te echamos de menos!", "Tęsknimy za Tobą!"),
            T("Sixseventris and Weightris are waiting for you.", "Sixseventris і Weightris чекають на тебе.", "Sixseventris und Weightris warten auf dich.", "Sixseventris et Weightris t'attendent.", "Sixseventris e Weightris ti aspettano.", "Sixseventris y Weightris te esperan.", "Sixseventris i Weightris czekają na Ciebie."),

            T("RANK", "РЕЙТИНГ", "RANG", "CLASSEMENT", "CLASSIFICA", "RANKING", "RANKING"),
            T("PRIVACY", "ПРИВАТНІСТЬ", "DATENSCHUTZ", "DONNÉES", "PRIVACY", "PRIVACIDAD", "PRYWATNOŚĆ"),
            T("CLOSE", "ЗАКРИТИ", "SCHLIESSEN", "FERMER", "CHIUDI", "CERRAR", "ZAMKNIJ"),
            T("PLAYER", "ГРАВЕЦЬ", "SPIELER", "JOUEUR", "GIOCATORE", "JUGADOR", "GRACZ"),
            T("BATTLES", "БОЇ", "KÄMPFE", "COMBATS", "BATTAGLIE", "BATALLAS", "WALKI"),
            T("SCORE", "РАХУНОК", "PUNKTE", "SCORE", "PUNTEGGIO", "PUNTOS", "WYNIK"),
            T("YOUR RANK", "ТВОЄ МІСЦЕ", "DEIN RANG", "TON RANG", "LA TUA POSIZIONE", "TU PUESTO", "TWOJE MIEJSCE"),
            T("NEW RECORD!", "НОВИЙ РЕКОРД!", "NEUER REKORD!", "NOUVEAU RECORD !", "NUOVO RECORD!", "¡NUEVO RÉCORD!", "NOWY REKORD!"),
            T("YOUR RANK: #{0}", "ТВОЄ МІСЦЕ: #{0}", "DEIN RANG: #{0}", "TON RANG : #{0}", "POSIZIONE: #{0}", "TU PUESTO: #{0}", "TWOJE MIEJSCE: #{0}"),
            T("YOUR RANK: #{0} OF {1}", "ТВОЄ МІСЦЕ: #{0} З {1}", "DEIN RANG: #{0} VON {1}", "TON RANG : #{0} SUR {1}", "POSIZIONE: #{0} SU {1}", "TU PUESTO: #{0} DE {1}", "TWOJE MIEJSCE: #{0} Z {1}"),

            // ----- Согласие на рекламу и оценка -----
            T("We show ads to keep\nthe game free. Please read", "Ми показуємо рекламу,\nщоб гра була безкоштовною.\nБудь ласка, прочитайте", "Wir zeigen Werbung,\num das Spiel kostenlos zu halten.\nBitte lies", "Nous affichons des pubs\npour garder le jeu gratuit.\nMerci de lire", "Mostriamo pubblicità\nper mantenere il gioco gratuito.\nLeggi", "Mostramos anuncios\npara que el juego sea gratis.\nPor favor, lee", "Pokazujemy reklamy,\naby gra była darmowa.\nPrzeczytaj"),
            T("Privacy Policy", "Політика конфіденційності", "Datenschutzerklärung", "Politique de confidentialité", "Informativa sulla privacy", "Política de privacidad", "Polityka prywatności"),
            T("Ad Consent", "Згода на рекламу", "Werbe-Einwilligung", "Consentement aux pubs", "Consenso pubblicitario", "Consentimiento de anuncios", "Zgoda na reklamy"),
            T("Allow personalized ads?", "Дозволити персоналізовану рекламу?", "Personalisierte Werbung erlauben?", "Autoriser les pubs personnalisées ?", "Consentire annunci personalizzati?", "¿Permitir anuncios personalizados?", "Zezwolić na reklamy spersonalizowane?"),
            T("ACCEPT", "ПРИЙНЯТИ", "AKZEPTIEREN", "ACCEPTER", "ACCETTA", "ACEPTAR", "AKCEPTUJ"),
            T("NO PERSONALIZED ADS", "БЕЗ ПЕРСОНАЛІЗАЦІЇ", "KEINE PERSONALISIERUNG", "SANS PERSONNALISATION", "SENZA PERSONALIZZAZIONE", "SIN PERSONALIZAR", "BEZ PERSONALIZACJI"),
            T("Enjoying the game?", "Подобається гра?", "Gefällt dir das Spiel?", "Le jeu te plaît ?", "Ti piace il gioco?", "¿Te gusta el juego?", "Podoba Ci się gra?"),

            // ----- Поиск соперника -----
            T("Searching for opponent...", "Шукаємо суперника...", "Gegner wird gesucht...", "Recherche d'un adversaire...", "Ricerca avversario...", "Buscando rival...", "Szukanie rywala..."),
            T("Opponent found!", "Суперника знайдено!", "Gegner gefunden!", "Adversaire trouvé !", "Avversario trovato!", "¡Rival encontrado!", "Znaleziono rywala!"),
            T("Battles: {0}", "Боїв: {0}", "Kämpfe: {0}", "Combats : {0}", "Battaglie: {0}", "Batallas: {0}", "Walki: {0}"),

            // ----- Подсказка в паузе (правило линии) -----
            T("MATCH {0} IN A ROW (COLOUR OR WEIGHT)", "ЗІБРАТИ {0} В РЯД (КОЛІР АБО ВАГА)", "{0} IN EINER REIHE (FARBE ODER GEWICHT)", "ALIGNE {0} DE SUITE (COULEUR OU POIDS)", "ALLINEA {0} IN FILA (COLORE O PESO)", "ALINEA {0} EN FILA (COLOR O PESO)", "UŁÓŻ {0} W RZĘDZIE (KOLOR LUB WAGA)"),
            T("MATCH {0} IN A ROW OR COLUMN (COLOUR OR WEIGHT)", "ЗІБРАТИ {0} В РЯД АБО СТОВПЕЦЬ (КОЛІР АБО ВАГА)", "{0} IN REIHE ODER SPALTE (FARBE ODER GEWICHT)", "ALIGNE {0} EN LIGNE OU COLONNE (COULEUR OU POIDS)", "ALLINEA {0} IN FILA O COLONNA (COLORE O PESO)", "ALINEA {0} EN FILA O COLUMNA (COLOR O PESO)", "UŁÓŻ {0} W RZĘDZIE LUB KOLUMNIE (KOLOR LUB WAGA)"),
            T("MATCH {0} COLOUR OR {1} WEIGHT IN A ROW", "ЗІБРАТИ {0} ОДНОГО КОЛЬОРУ АБО {1} ОДНІЄЇ ВАГИ В РЯД", "{0} GLEICHE FARBE ODER {1} GLEICHES GEWICHT IN EINER REIHE", "{0} DE MÊME COULEUR OU {1} DE MÊME POIDS DE SUITE", "{0} DELLO STESSO COLORE O {1} DELLO STESSO PESO IN FILA", "{0} DEL MISMO COLOR O {1} DEL MISMO PESO EN FILA", "{0} TEGO SAMEGO KOLORU LUB {1} O TEJ SAMEJ WADZE W RZĘDZIE"),
            T("MATCH {0} COLOUR OR {1} WEIGHT IN A ROW OR COLUMN", "ЗІБРАТИ {0} ОДНОГО КОЛЬОРУ АБО {1} ОДНІЄЇ ВАГИ В РЯД АБО СТОВПЕЦЬ", "{0} GLEICHE FARBE ODER {1} GLEICHES GEWICHT IN REIHE ODER SPALTE", "{0} DE MÊME COULEUR OU {1} DE MÊME POIDS EN LIGNE OU COLONNE", "{0} DELLO STESSO COLORE O {1} DELLO STESSO PESO IN FILA O COLONNA", "{0} DEL MISMO COLOR O {1} DEL MISMO PESO EN FILA O COLUMNA", "{0} TEGO SAMEGO KOLORU LUB {1} O TEJ SAMEJ WADZE W RZĘDZIE LUB KOLUMNIE"),
            T("MATCH 4 IN A ROW", "ЗІБРАТИ 4 В РЯД", "4 IN EINER REIHE", "ALIGNE 4 DE SUITE", "ALLINEA 4 IN FILA", "ALINEA 4 EN FILA", "UŁÓŻ 4 W RZĘDZIE"),

            // ----- Обучение -----
            T("Tap to start your first game!", "Натисни, щоб почати першу гру!", "Tippe, um dein erstes Spiel zu starten!", "Touche pour lancer ta première partie !", "Tocca per iniziare la tua prima partita!", "¡Toca para empezar tu primera partida!", "Dotknij, aby zacząć pierwszą grę!"),
            T("Tutorial complete!\nHave fun!", "Навчання завершено!\nГарної гри!", "Tutorial abgeschlossen!\nViel Spaß!", "Tutoriel terminé !\nAmuse-toi bien !", "Tutorial completato!\nBuon divertimento!", "¡Tutorial completado!\n¡Diviértete!", "Samouczek ukończony!\nMiłej zabawy!"),
            T("Tap the pause button", "Натисни кнопку паузи", "Tippe auf die Pause-Taste", "Touche le bouton pause", "Tocca il pulsante pausa", "Toca el botón de pausa", "Dotknij przycisku pauzy"),
            T("Tap  i  to learn how to play", "Натисни  i,  щоб дізнатися, як грати", "Tippe auf  i  für die Spielanleitung", "Touche  i  pour apprendre à jouer", "Tocca  i  per imparare a giocare", "Toca  i  para aprender a jugar", "Dotknij  i,  aby poznać zasady"),
            T("Swipe up to read the rules", "Проведи вгору, щоб прочитати правила", "Wische nach oben, um die Regeln zu lesen", "Glisse vers le haut pour lire les règles", "Scorri verso l'alto per leggere le regole", "Desliza hacia arriba para leer las reglas", "Przesuń w górę, aby przeczytać zasady"),
            T("Tap OK", "Натисни ОК", "Tippe auf OK", "Touche OK", "Tocca OK", "Toca OK", "Dotknij OK"),
            T("Tap to continue", "Натисни, щоб продовжити", "Tippe, um fortzufahren", "Touche pour continuer", "Tocca per continuare", "Toca para continuar", "Dotknij, aby kontynuować"),
            T("Tap a chip to pick it up", "Натисни фішку, щоб взяти її", "Tippe auf einen Chip, um ihn aufzunehmen", "Touche un jeton pour le prendre", "Tocca una fiche per prenderla", "Toca una ficha para cogerla", "Dotknij żetonu, aby go podnieść"),
            T("Swipe left or right to move the chip", "Проведи вліво чи вправо, щоб посунути фішку", "Wische nach links oder rechts, um den Chip zu bewegen", "Glisse à gauche ou à droite pour déplacer le jeton", "Scorri a sinistra o a destra per spostare la fiche", "Desliza a izquierda o derecha para mover la ficha", "Przesuń w lewo lub w prawo, aby przesunąć żeton"),
            T("Swipe down on the chip to drop it", "Проведи вниз по фішці, щоб скинути її", "Wische auf dem Chip nach unten, um ihn fallen zu lassen", "Glisse vers le bas sur le jeton pour le lâcher", "Scorri verso il basso sulla fiche per lasciarla cadere", "Desliza hacia abajo sobre la ficha para soltarla", "Przesuń żeton w dół, aby go upuścić"),
            T("Pick this heavier chip", "Візьми цю важчу фішку", "Nimm diesen schwereren Chip", "Prends ce jeton plus lourd", "Prendi questa fiche più pesante", "Coge esta ficha más pesada", "Weź ten cięższy żeton"),
            T("Tap here to move the chip to the other pan", "Натисни тут, щоб перенести фішку на іншу чашу", "Tippe hier, um den Chip auf die andere Schale zu legen", "Touche ici pour mettre le jeton sur l'autre plateau", "Tocca qui per spostare la fiche sull'altro piatto", "Toca aquí para pasar la ficha al otro plato", "Dotknij tutaj, aby przenieść żeton na drugą szalę"),
            T("Swipe down to drop it", "Проведи вниз, щоб скинути її", "Wische nach unten, um ihn fallen zu lassen", "Glisse vers le bas pour le lâcher", "Scorri verso il basso per lasciarla cadere", "Desliza hacia abajo para soltarla", "Przesuń w dół, aby go upuścić"),
            T("The number on a chip is its weight:\nthe heavier pan goes down!", "Число на фішці - це її вага:\nважча чаша опускається!", "Die Zahl auf dem Chip ist sein Gewicht:\ndie schwerere Schale sinkt!", "Le nombre sur un jeton est son poids :\nle plateau le plus lourd descend !", "Il numero sulla fiche è il suo peso:\nil piatto più pesante scende!", "El número de la ficha es su peso:\n¡el plato más pesado baja!", "Liczba na żetonie to jego waga:\ncięższa szala opada!"),
            T("Swipe left or right to move the piece", "Проведи вліво чи вправо, щоб посунути фігуру", "Wische nach links oder rechts, um die Figur zu bewegen", "Glisse à gauche ou à droite pour déplacer la pièce", "Scorri a sinistra o a destra per spostare il pezzo", "Desliza a izquierda o derecha para mover la pieza", "Przesuń w lewo lub w prawo, aby przesunąć figurę"),
            T("Tap to rotate the piece", "Натисни, щоб повернути фігуру", "Tippe, um die Figur zu drehen", "Touche pour faire pivoter la pièce", "Tocca per ruotare il pezzo", "Toca para girar la pieza", "Dotknij, aby obrócić figurę"),
            T("Swipe down to drop the piece", "Проведи вниз, щоб скинути фігуру", "Wische nach unten, um die Figur fallen zu lassen", "Glisse vers le bas pour lâcher la pièce", "Scorri verso il basso per far cadere il pezzo", "Desliza hacia abajo para soltar la pieza", "Przesuń w dół, aby upuścić figurę"),
            T("Match 4 chips of one colour in a row\nor a column to clear them!", "Збери 4 фішки одного кольору в ряд\nабо стовпець, щоб прибрати їх!", "Bringe 4 Chips einer Farbe in eine Reihe\noder Spalte, um sie zu entfernen!", "Aligne 4 jetons de la même couleur en ligne\nou en colonne pour les effacer !", "Allinea 4 fiche dello stesso colore in fila\no in colonna per eliminarle!", "¡Alinea 4 fichas del mismo color en fila\no columna para eliminarlas!", "Ułóż 4 żetony tego samego koloru w rzędzie\nlub kolumnie, aby je usunąć!"),

            // ----- Окно "Как играть" -----
            T("The number on a chip is its weight: the heavier pan goes down. Keep the scales in balance!", "Число на фішці - це її вага: важча чаша опускається. Тримай ваги в рівновазі!", "Die Zahl auf dem Chip ist sein Gewicht: Die schwerere Schale sinkt. Halte die Waage im Gleichgewicht!", "Le nombre sur un jeton est son poids : le plateau le plus lourd descend. Garde la balance en équilibre !", "Il numero sulla fiche è il suo peso: il piatto più pesante scende. Tieni la bilancia in equilibrio!", "El número de la ficha es su peso: el plato más pesado baja. ¡Mantén la balanza en equilibrio!", "Liczba na żetonie to jego waga: cięższa szala opada. Utrzymuj wagi w równowadze!"),
            T("MATCH 4: COLOUR", "4 В РЯД: КОЛІР", "4 GLEICHE: FARBE", "ALIGNER 4 : COULEUR", "ALLINEA 4: COLORE", "ALINEA 4: COLOR", "UŁÓŻ 4: KOLOR"),
            T("Line up 4 chips of one colour in a row or a column and they disappear.", "Збери 4 фішки одного кольору в ряд або стовпець, і вони зникнуть.", "Bringe 4 Chips einer Farbe in eine Reihe oder Spalte, dann verschwinden sie.", "Aligne 4 jetons de la même couleur en ligne ou en colonne et ils disparaissent.", "Allinea 4 fiche dello stesso colore in fila o in colonna e spariranno.", "Alinea 4 fichas del mismo color en fila o columna y desaparecerán.", "Ułóż 4 żetony tego samego koloru w rzędzie lub kolumnie, a znikną."),
            T("MATCH 4: WEIGHT", "4 В РЯД: ВАГА", "4 GLEICHE: GEWICHT", "ALIGNER 4 : POIDS", "ALLINEA 4: PESO", "ALINEA 4: PESO", "UŁÓŻ 4: WAGA"),
            T("4 chips of the same weight (the same number) in a row or a column disappear too, whatever their colours.", "4 фішки однієї ваги (одного числа) в ряд або стовпець теж зникають, незалежно від кольору.", "4 Chips mit gleichem Gewicht (gleicher Zahl) in einer Reihe oder Spalte verschwinden ebenfalls, egal welche Farbe sie haben.", "4 jetons de même poids (même nombre) en ligne ou en colonne disparaissent aussi, quelles que soient leurs couleurs.", "Anche 4 fiche con lo stesso peso (lo stesso numero) in fila o in colonna spariscono, qualunque sia il loro colore.", "4 fichas del mismo peso (el mismo número) en fila o columna también desaparecen, sin importar su color.", "4 żetony o tej samej wadze (tej samej liczbie) w rzędzie lub kolumnie też znikają, niezależnie od koloru."),
            T("LIGHT MODE: COLOUR", "ЛЕГКИЙ РЕЖИМ: КОЛІР", "LEICHT: FARBE", "MODE FACILE : COULEUR", "MODALITÀ FACILE: COLORE", "MODO FÁCIL: COLOR", "TRYB ŁATWY: KOLOR"),
            T("Line up 4 chips of one colour in a row and they disappear.", "Збери 4 фішки одного кольору в ряд, і вони зникнуть.", "Bringe 4 Chips einer Farbe in eine Reihe, dann verschwinden sie.", "Aligne 4 jetons de la même couleur en ligne et ils disparaissent.", "Allinea 4 fiche dello stesso colore in fila e spariranno.", "Alinea 4 fichas del mismo color en fila y desaparecerán.", "Ułóż 4 żetony tego samego koloru w rzędzie, a znikną."),
            T("LIGHT MODE: WEIGHT", "ЛЕГКИЙ РЕЖИМ: ВАГА", "LEICHT: GEWICHT", "MODE FACILE : POIDS", "MODALITÀ FACILE: PESO", "MODO FÁCIL: PESO", "TRYB ŁATWY: WAGA"),
            T("5 chips of the same weight (the same number) in a row disappear too, whatever their colours.", "5 фішок однієї ваги (одного числа) в ряд теж зникають, незалежно від кольору.", "5 Chips mit gleichem Gewicht (gleicher Zahl) in einer Reihe verschwinden ebenfalls, egal welche Farbe sie haben.", "5 jetons de même poids (même nombre) en ligne disparaissent aussi, quelles que soient leurs couleurs.", "Anche 5 fiche con lo stesso peso (lo stesso numero) in fila spariscono, qualunque sia il loro colore.", "5 fichas del mismo peso (el mismo número) en fila también desaparecen, sin importar su color.", "5 żetonów o tej samej wadze (tej samej liczbie) w rzędzie też znika, niezależnie od koloru."),
            T("HARD MODE: COLOUR", "СКЛАДНИЙ РЕЖИМ: КОЛІР", "SCHWER: FARBE", "MODE DIFFICILE : COULEUR", "MODALITÀ DIFFICILE: COLORE", "MODO DIFÍCIL: COLOR", "TRYB TRUDNY: KOLOR"),
            T("Fill a whole row with chips of one colour.", "Заповни цілий ряд фішками одного кольору.", "Fülle eine ganze Reihe mit Chips einer Farbe.", "Remplis toute une ligne avec des jetons de la même couleur.", "Riempi un'intera fila con fiche dello stesso colore.", "Llena una fila entera con fichas del mismo color.", "Wypełnij cały rząd żetonami jednego koloru."),
            T("HARD MODE: WEIGHT", "СКЛАДНИЙ РЕЖИМ: ВАГА", "SCHWER: GEWICHT", "MODE DIFFICILE : POIDS", "MODALITÀ DIFFICILE: PESO", "MODO DIFÍCIL: PESO", "TRYB TRUDNY: WAGA"),
            T("A whole row of chips with the same weight (the same number) disappears, whatever their colours.", "Цілий ряд фішок однієї ваги (одного числа) зникає, незалежно від кольору.", "Eine ganze Reihe Chips mit gleichem Gewicht (gleicher Zahl) verschwindet, egal welche Farbe sie haben.", "Toute une ligne de jetons de même poids (même nombre) disparaît, quelles que soient leurs couleurs.", "Un'intera fila di fiche con lo stesso peso (lo stesso numero) sparisce, qualunque sia il loro colore.", "Una fila entera de fichas del mismo peso (el mismo número) desaparece, sin importar su color.", "Cały rząd żetonów o tej samej wadze (tej samej liczbie) znika, niezależnie od koloru."),
            T("BALANCE", "РІВНОВАГА", "GLEICHGEWICHT", "ÉQUILIBRE", "EQUILIBRIO", "EQUILIBRIO", "RÓWNOWAGA"),
            T("CLEAR THE FIELD", "ОЧИСТИ ПОЛЕ", "FELD LEEREN", "VIDE LE TERRAIN", "SVUOTA IL CAMPO", "VACÍA EL CAMPO", "WYCZYŚĆ POLE"),
            T("Remove every chip from the scales: fireworks and 1000 bonus points!", "Прибери всі фішки з ваг: салют і 1000 призових очок!", "Entferne alle Chips von den Waagen: Feuerwerk und 1000 Bonuspunkte!", "Retire tous les jetons des balances : feu d'artifice et 1000 points bonus !", "Togli tutte le fiche dalle bilance: fuochi d'artificio e 1000 punti bonus!", "Quita todas las fichas de las balanzas: ¡fuegos artificiales y 1000 puntos extra!", "Usuń wszystkie żetony z wag: fajerwerki i 1000 punktów bonusowych!"),
            T("FIELD CLEARED!", "ПОЛЕ ЧИСТЕ!", "FELD GELEERT!", "TERRAIN VIDÉ !", "CAMPO LIBERO!", "¡CAMPO VACÍO!", "POLE CZYSTE!"),
            T("Put chips on both pans so that the weights on every scale are equal. When all the scales are in balance, the stones light up and the bottom line of chips disappears.", "Розклади фішки на обидві чаші так, щоб вага на кожних вагах була однаковою. Коли всі ваги в рівновазі, камені спалахують, а нижній ряд фішок зникає.", "Lege Chips auf beide Schalen, sodass das Gewicht auf jeder Waage gleich ist. Sind alle Waagen im Gleichgewicht, leuchten die Steine auf und die unterste Chipreihe verschwindet.", "Place des jetons sur les deux plateaux pour que les poids de chaque balance soient égaux. Quand toutes les balances sont en équilibre, les pierres s'illuminent et la ligne de jetons du bas disparaît.", "Metti le fiche su entrambi i piatti in modo che i pesi di ogni bilancia siano uguali. Quando tutte le bilance sono in equilibrio, le pietre si illuminano e la fila di fiche in basso sparisce.", "Pon fichas en ambos platos para que los pesos de cada balanza sean iguales. Cuando todas las balanzas estén en equilibrio, las piedras se iluminan y la fila inferior de fichas desaparece.", "Połóż żetony na obu szalach tak, aby ciężary na każdej wadze były równe. Gdy wszystkie wagi są w równowadze, kamienie się zapalają, a dolny rząd żetonów znika."),
            T("GOLD 6: HEAVY", "ЗОЛОТА 6: ВАЖКА", "GOLD 6: SCHWER", "OR 6 : LOURD", "ORO 6: PESANTE", "ORO 6: PESADO", "ZŁOTA 6: CIĘŻKA"),
            T("The pan with the 6 slams down. Chips of the other pan fly away to random scales: all of them if the 6 side is already heavier, otherwise only the extra weight from the top. A 7 never flies away.", "Чаша з шісткою різко опускається. Фішки з іншої чаші розлітаються на випадкові ваги: усі, якщо сторона шістки вже важча, інакше лише зайва вага зверху. Сімка ніколи не відлітає.", "Die Schale mit der 6 schlägt nach unten. Die Chips der anderen Schale fliegen auf zufällige Waagen: alle, wenn die Seite mit der 6 schon schwerer ist, sonst nur das Übergewicht von oben. Eine 7 fliegt nie weg.", "Le plateau avec le 6 s'abat. Les jetons de l'autre plateau s'envolent vers des balances au hasard : tous si le côté du 6 est déjà plus lourd, sinon seulement l'excédent du haut. Un 7 ne s'envole jamais.", "Il piatto con il 6 crolla verso il basso. Le fiche dell'altro piatto volano su bilance a caso: tutte se il lato del 6 è già più pesante, altrimenti solo il peso in eccesso dall'alto. Un 7 non vola mai via.", "El plato con el 6 se desploma. Las fichas del otro plato salen volando a balanzas al azar: todas si el lado del 6 ya pesa más, y si no, solo el peso sobrante de arriba. Un 7 nunca sale volando.", "Szala z szóstką gwałtownie opada. Żetony z drugiej szali odlatują na losowe wagi: wszystkie, jeśli strona szóstki jest już cięższa, w przeciwnym razie tylko nadwyżka z góry. Siódemka nigdy nie odlatuje."),
            T("GOLD 7: BLAST", "ЗОЛОТА 7: ВИБУХ", "GOLD 7: EXPLOSION", "OR 7 : EXPLOSION", "ORO 7: ESPLOSIONE", "ORO 7: EXPLOSIÓN", "ZŁOTA 7: WYBUCH"),
            T("The 7 explodes: the chips all around it (above, below, left, right and the corners, a 3 x 3 square) disappear.", "Сімка вибухає: усі фішки навколо неї (зверху, знизу, ліворуч, праворуч і по кутах, квадрат 3 x 3) зникають.", "Die 7 explodiert: Alle Chips um sie herum (oben, unten, links, rechts und die Ecken, ein 3 x 3-Quadrat) verschwinden.", "Le 7 explose : tous les jetons autour (au-dessus, en dessous, à gauche, à droite et les coins, un carré de 3 x 3) disparaissent.", "Il 7 esplode: tutte le fiche intorno (sopra, sotto, a sinistra, a destra e gli angoli, un quadrato 3 x 3) spariscono.", "El 7 explota: todas las fichas a su alrededor (arriba, abajo, izquierda, derecha y las esquinas, un cuadrado de 3 x 3) desaparecen.", "Siódemka wybucha: wszystkie żetony wokół niej (nad, pod, po lewej, po prawej i w rogach, kwadrat 3 x 3) znikają."),
            T("COMBO 7 + 7", "КОМБО 7 + 7", "KOMBO 7 + 7", "COMBO 7 + 7", "COMBO 7 + 7", "COMBO 7 + 7", "KOMBO 7 + 7"),
            T("Two sevens side by side: 2 chips in every direction around them (left, right, above and below, a big square) disappear.", "Дві сімки поруч: 2 фішки в кожному напрямку навколо них (ліворуч, праворуч, зверху і знизу, великий квадрат) зникають.", "Zwei Siebenen nebeneinander: 2 Chips in jede Richtung um sie herum (links, rechts, oben und unten, ein großes Quadrat) verschwinden.", "Deux 7 côte à côte : 2 jetons dans chaque direction autour d'eux (à gauche, à droite, au-dessus et en dessous, un grand carré) disparaissent.", "Due 7 affiancati: 2 fiche in ogni direzione intorno a loro (a sinistra, a destra, sopra e sotto, un grande quadrato) spariscono.", "Dos 7 juntos: 2 fichas en cada dirección a su alrededor (izquierda, derecha, arriba y abajo, un cuadrado grande) desaparecen.", "Dwie siódemki obok siebie: 2 żetony w każdym kierunku wokół nich (w lewo, w prawo, w górę i w dół, duży kwadrat) znikają."),
            T("COMBO 6 + 6", "КОМБО 6 + 6", "KOMBO 6 + 6", "COMBO 6 + 6", "COMBO 6 + 6", "COMBO 6 + 6", "KOMBO 6 + 6"),
            T("Two sixes side by side: both of their columns disappear.", "Дві шістки поруч: обидва їхні стовпці зникають.", "Zwei Sechsen nebeneinander: Beide Spalten verschwinden.", "Deux 6 côte à côte : leurs deux colonnes disparaissent.", "Due 6 affiancati: entrambe le loro colonne spariscono.", "Dos 6 juntos: sus dos columnas desaparecen.", "Dwie szóstki obok siebie: obie ich kolumny znikają."),
            T("COMBO 6 ON 6", "КОМБО 6 НА 6", "KOMBO 6 AUF 6", "COMBO 6 SUR 6", "COMBO 6 SU 6", "COMBO 6 SOBRE 6", "KOMBO 6 NA 6"),
            T("One six on top of another: both of their horizontal lines disappear across the whole field.", "Одна шістка на іншій: обидві їхні горизонтальні лінії зникають по всьому полю.", "Eine Sechs auf einer anderen: Beide waagerechten Linien verschwinden über das ganze Feld.", "Un 6 sur un autre : leurs deux lignes horizontales disparaissent sur tout le terrain.", "Un 6 sopra un altro: entrambe le loro linee orizzontali spariscono su tutto il campo.", "Un 6 sobre otro: sus dos líneas horizontales desaparecen en todo el campo.", "Jedna szóstka na drugiej: obie ich poziome linie znikają na całym polu."),
            T("COMBO 6 + 7", "КОМБО 6 + 7", "KOMBO 6 + 7", "COMBO 6 + 7", "COMBO 6 + 7", "COMBO 6 + 7", "KOMBO 6 + 7"),
            T("Six and seven together make a cross: the lines and the columns of both chips disappear.", "Шістка і сімка разом утворюють хрест: лінії та стовпці обох фішок зникають.", "Sechs und Sieben zusammen bilden ein Kreuz: Die Linien und Spalten beider Chips verschwinden.", "Un 6 et un 7 ensemble forment une croix : les lignes et les colonnes des deux jetons disparaissent.", "Sei e sette insieme formano una croce: le linee e le colonne di entrambe le fiche spariscono.", "Un seis y un siete juntos forman una cruz: las líneas y columnas de ambas fichas desaparecen.", "Szóstka i siódemka razem tworzą krzyż: linie i kolumny obu żetonów znikają."),
        };

        private static Dictionary<string, string[]> _index;

        // Строка таблицы: английский текст и переводы в порядке SupportedCodes
        private static string[] T(params string[] row) => row;

        private static Dictionary<string, string[]> Index
        {
            get
            {
                if (_index == null)
                {
                    _index = new Dictionary<string, string[]>(Table.Length);
                    foreach (string[] row in Table)
                        _index[row[0]] = row;
                }

                return _index;
            }
        }

        /// <summary>Текст на текущем языке; сам английский текст, если его нет в таблице.</summary>
        public static string Get(string english)
        {
            return TryGet(english, out string value) ? value : (english ?? string.Empty);
        }

        /// <summary>false, если текста нет в таблице. Для английского (индекс 0) возвращает исходный текст.</summary>
        public static bool TryGet(string english, out string value)
        {
            value = null;

            if (string.IsNullOrEmpty(english))
            {
                return false;
            }

            if (!Index.TryGetValue(english, out string[] row))
            {
                return false;
            }

            int language = LocalizationManager.Instance.CurrentIndex;
            value = language > 0 && language < row.Length && !string.IsNullOrEmpty(row[language]) ? row[language] : row[0];
            return true;
        }

        /// <summary>Get с аргументами string.Format (для шаблонов вида "Battles: {0}").</summary>
        public static string Format(string english, params object[] args)
        {
            return string.Format(Get(english), args);
        }
    }
}
