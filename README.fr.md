<p align="center"><a href="README.md">English</a> | <a href="README.fr.md">Français</a> | <a href="README.ar.md">العربية</a> | <a href="README.darija.md">الدارجة</a></p>

<p align="center"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/hero-dark.svg"><img alt="Système de réservation d'hôtel : WPF et MVC sur un noyau commun" src="docs/images/hero.svg" width="100%"></picture></p>

# Système de réservation d'hôtel (Mini-Projet DotNet 2026/27)

Un hôtel a besoin de deux programmes qui partagent le même cerveau : un **back office de bureau** pour le personnel (WPF) et un **site web** pour les clients (ASP.NET Core MVC). Les deux ne font qu'afficher des écrans. Le vrai travail (règles de réservation, paiements, PDF, e-mail, rapports) vit dans une seule bibliothèque partagée : une règle est écrite une fois et marche partout.

**En une phrase :** les clients réservent sur le site, le personnel gère tout dans l'application de bureau, et les deux utilisent la même logique métier.

## Ce que fait le projet

| Pour les clients (site web) | Pour le personnel (back office WPF) |
|---|---|
| Créer un compte et se connecter | Se connecter en tant qu'employé |
| Chercher les chambres libres pour des dates | Tableau de bord : occupation, arrivées, départs, revenus, alertes |
| Réserver et recevoir un e-mail de confirmation | Réservations : recherche, filtre, tri, pages, check-in, check-out, annulation |
| Télécharger un bon PDF avec un QR code | Enregistrer des paiements (jamais plus que le solde) |
| Voir « mes réservations » | Chambres et types de chambre, mise hors service |
| | Clients et employés : ajouter, modifier, supprimer |
| | Import CSV des types de chambre, export des réservations en CSV et Excel |

## Comment le code est organisé (Clean Architecture)

<p align="center"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/architecture-dark.svg"><img alt="Couches de la Clean Architecture du projet hôtel" src="docs/images/architecture.svg" width="100%"></picture></p>

Pensez à un oignon. Le **centre** (Domain) contient les règles métier pures et ne sait rien des bases de données ni des écrans. Autour, la couche **Application** décrit les cas d'usage (« réserver une chambre », « enregistrer un paiement ») et liste ce dont elle a besoin à l'extérieur sous forme de **ports** (interfaces comme `IEmailSender`). La couche **Infrastructure** branche de vrais outils sur ces ports : SQLite via EF Core, QuestPDF pour les PDF, QRCoder pour les QR codes, ClosedXML pour Excel, un fichier log ou SMTP pour l'e-mail. Les deux écrans (**Hotel.Web** et **Hotel.Wpf**) sont à l'extérieur et appellent seulement les cas d'usage.

La règle : **les flèches vont toujours vers l'intérieur**. Grâce à cela, on peut remplacer SQLite ou la bibliothèque PDF sans toucher à une seule règle métier, et chaque règle se teste sans écran ni base de données.

| Projet | Rôle |
|---|---|
| `Hotel.Domain` | Entités (Client, Room, RoomType, Reservation, Payment, AppUser) et `StayRules` (chevauchement, nuits, prix) |
| `Hotel.Application` | Services : Booking, ClientAccount, Staff, ClientAdmin, Catalog, ReservationAdmin, Dashboard, DataExchange, et les ports |
| `Hotel.Infrastructure` | EF Core + SQLite, hachage PBKDF2, bon QuestPDF + QRCoder, ClosedXML, e-mail (log ou SMTP), branchement `AddHotel(...)` |
| `Hotel.Web` | Front office MVC, authentification par cookie, Bootstrap |
| `Hotel.Wpf` | Back office WPF, MVVM, vues légères |
| `Hotel.Tests` | Tests xUnit sur une base SQLite en mémoire |

### SOLID, en mots simples

- **S (un seul rôle) :** un service par domaine métier. Contrôleurs et view models traduisent seulement entre un écran et un service.
- **O (étendre sans modifier) :** un nouveau canal d'e-mail est une nouvelle classe derrière `IEmailSender`. C'est ainsi que SMTP a été ajouté.
- **L et I (interfaces petites et fiables) :** de petits ports comme `IClock` et `IPasswordHasher`, pour qu'un faux se comporte comme le vrai en test.
- **D (dépendre d'abstractions) :** Application définit les interfaces, Infrastructure les implémente, et chaque application les relie une fois au démarrage.

## Une réservation, étape par étape

<p align="center"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/booking-dark.svg"><img alt="Parcours de réservation : du client à l'e-mail de confirmation et au bon PDF" src="docs/images/booking.svg" width="100%"></picture></p>

1. Le client choisit des dates et ne voit que les chambres vraiment libres.
2. `StayRules` vérifie qu'aucune autre réservation ne chevauche (le jour du départ est libre pour le client suivant) et calcule nuits x prix.
3. La réservation est enregistrée en une seule transaction. En cas d'échec, rien n'est enregistré.
4. Un e-mail de confirmation part en asynchrone : la page n'attend pas.
5. Un bon PDF est généré avec un QR code qui contient le code de réservation.
6. Seul le propriétaire de la réservation peut télécharger le bon.

## Règles de statut d'une réservation

<p align="center"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/statuses-dark.svg"><img alt="Transitions de statut autorisées" src="docs/images/statuses.svg" width="100%"></picture></p>

Une réservation avance seulement : Pending, Confirmed, CheckedIn, CheckedOut. Elle ne peut être annulée qu'avant le check-in. Le code refuse tout autre changement, et un paiement ne peut jamais dépasser le solde restant.

## Qualité

<p align="center"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/tests-dark.svg"><img alt="Nombre de tests par étape : 9, 11, 22, 24, 26, 32" src="docs/images/tests.svg" width="100%"></picture></p>

34 tests automatiques passent. Ils couvrent le chevauchement, la réservation, le bon et le QR (le QR se décode en code de réservation), l'accès réservé au propriétaire, le personnel, le catalogue, les paiements, les statuts, recherche/tri/pagination, les alertes, les exports CSV et Excel, l'import CSV et l'échec SMTP. Sécurité de base : mots de passe hachés et salés (PBKDF2), jetons anti-falsification, bons réservés au propriétaire, et export CSV qui neutralise les formules de tableur.

## Comment lancer (étapes simples)

1. Installer le **SDK .NET 10** (https://dotnet.microsoft.com/download). Vérifier avec `dotnet --version`.
2. Ouvrir un terminal dans le dossier du projet (celui qui contient `HotelApp.slnx`). Dans VS Code : Fichier, Ouvrir le dossier, puis Terminal, Nouveau terminal.
3. Lancer les commandes ci-dessous, une par une. Le site et l'application WPF sont deux programmes séparés : arrêter l'un (Ctrl+C) avant de lancer l'autre dans le même terminal, ou ouvrir un second terminal.
4. Ouvrir http://localhost:5077 dans un navigateur pour le site. La fenêtre WPF s'ouvre toute seule (Windows seulement ; sous Linux ou macOS seuls les tests et le site tournent).

```
dotnet test                                  # 34 tests should pass
dotnet run --project src/Hotel.Web           # front office: http://localhost:5077
dotnet run --project src/Hotel.Wpf           # back office window (Windows only)
```

Compte démo du personnel pour WPF : `admin@hotel.local` / `Admin12345` (à changer dans l'onglet Employees). Les clients s'inscrivent eux-mêmes sur le site.

Au premier lancement, la base et des chambres de démo sont créées. Données et logs :
- Web : `src/Hotel.Web/App_Data/` (`hotel.db`, `logs/emails.log`, `logs/app.log`)
- WPF : `%LocalAppData%\HotelApp\` (`hotel.db`, `emails.log`, `app.log`). Définir `HOTEL_DATA_DIR` pour un autre dossier.

Par défaut les deux applications ont chacune leur base. Pour en partager une, pointez les deux vers le même dossier.

**Vrais e-mails (optionnel).** Par défaut, les e-mails de confirmation sont écrits dans `emails.log`. Pour les envoyer vraiment, définissez ces variables d'environnement avant le démarrage : `HOTEL_SMTP_HOST`, `HOTEL_SMTP_PORT` (587), `HOTEL_SMTP_USER`, `HOTEL_SMTP_PASSWORD`, `HOTEL_SMTP_FROM`, `HOTEL_SMTP_SSL` (`false` to turn off SSL). Un envoi échoué est écrit dans le log et ne bloque jamais une réservation.

**PostgreSQL au lieu de SQLite (optionnel).** Le fournisseur se change par configuration, sans toucher au code. La démo la plus simple est Docker (fichier compose inclus : PostgreSQL + Mailpit, un faux serveur SMTP avec boîte aux lettres web) :

```
docker compose up -d                     # starts PostgreSQL (localhost:5432) and Mailpit (fake SMTP)
docker compose down                      # stops the stack
```

Puis lancer le site contre eux (une ligne) :

```
HOTEL_DB_PROVIDER=postgres HOTEL_SMTP_HOST=localhost HOTEL_SMTP_PORT=1025 HOTEL_SMTP_SSL=false dotnet run --project src/Hotel.Web
```

Mailpit capture chaque e-mail envoyé : ouvrir http://localhost:8025 pour la boîte web. `HOTEL_DB_CONNECTION` remplace la chaîne par défaut `Host=localhost;Port=5432;Database=hotel;Username=hotel;Password=hotel`.

**Resend au lieu de SMTP (optionnel).** SMTP reste l'expéditeur réel par défaut. L'API Resend (https://resend.com) est disponible comme second adaptateur : définir `HOTEL_EMAIL_PROVIDER=resend` et mettre la clé dans `RESEND_API_KEY` (variable d'environnement uniquement, jamais dans le code ni dans un fichier ; `HOTEL_RESEND_FROM` définit l'expéditeur). Sans clé, retour au fichier log.


## Presentation

Un diaporama anime sur l'architecture se trouve dans [`presentation/`](presentation/) : ouvrez `Hotel_ISGI_Azli_Deck.html` dans un navigateur (hors ligne, fleches pour avancer, F pour le plein ecran). Une copie PDF est a cote.

## Remarques honnêtes

- Les fenêtres WPF ont été écrites et compilées sous Linux, et la logique derrière chaque bouton est testée, mais les fenêtres n'ont pas encore été ouvertes sous Windows. Prévoir de petits ajustements de mise en page au premier lancement.
- Le tri par prix n'est pas proposé, car SQLite ne sait pas trier les décimaux en SQL.
- Un client créé par le personnel ne peut pas se connecter tant qu'il ne s'est pas inscrit sur le site.
- Les schémas animés sont générés par `docs/images/build-readme-art.py` (Python 3 seulement).
