# PressiGest – Gestion de pressing

Application de bureau Windows qui suit chaque vêtement **du dépôt au retrait ou à la livraison** :
le caissier enregistre la commande — **un ou plusieurs vêtements, chacun avec son service** — et le choix du client (retrait au pressing
ou livraison à domicile), l'application l'envoie au laveur ou directement au repasseur,
le client reçoit un email quand sa commande est prête, le livreur apporte les commandes
à livrer, et une commande non retirée un mois après est annoncée puis vendue.

Projet de groupe – Keyce Informatique & Intelligence Artificielle, Bachelor 2.
Référence fonctionnelle : **Cahier des charges v2** (dossier `docs/`).

---

## Fonctionnalités

| Module | Ce qu'il fait |
| --- | --- |
| Connexion et utilisateurs | Connexion par identifiant, 5 rôles, menu adapté au rôle |
| Clients | Fiche client (téléphone et email obligatoires), adresse, historique, reste à payer |
| Services et tarifs | 4 services, prix fixe par vêtement **et** par service (grille de tarifs) ; une commande peut mélanger plusieurs services |
| Dépôt | Client, vêtements avec **un service par vêtement**, **retrait ou livraison**, total automatique, paiement, ticket imprimé |
| Atelier | Files du laveur et du repasseur, express en premier, notification à chaque nouvelle commande |
| Paiements | Seulement notés : espèces, Orange Money, MTN Mobile Money ; au dépôt, au retrait ou au livreur |
| Retrait | Recherche par ticket ou téléphone, vérification des articles, paiement du reste, validation |
| Livraison | File du livreur dès le dépôt, notifications, départ, paiement du reste, « Livrée » ou échec |
| Emails | « Commande prête » et « Avertissement de mise en vente », envoyés automatiquement |
| Ventes | Vente des vêtements non retirés après avertissement et délai de grâce |
| Paramètres | Délais, frais de livraison, coordonnées du pressing, compte email |
| Tableau de bord | Commandes par statut, encaissé du jour, alertes |
| Finances (admin) | Recettes par période : encaissé, ventes de vêtements, facturé par service, modes de paiement, reste à recevoir, graphique, export Excel (CSV) |

## Rôles

| Rôle | Ce qu'il fait |
| --- | --- |
| Administrateur (gérant) | Tout, plus : comptes, services, prix, paramètres, annulation, ventes |
| Caissier | Clients, dépôts (choix retrait ou livraison), paiements, retraits, tickets |
| Laveur | Reçoit les commandes à laver, commence et termine le lavage |
| Repasseur | Reçoit les commandes lavées et les « repassage seul », termine le repassage |
| Livreur | Voit dès le dépôt les commandes à livrer, part en livraison, encaisse le reste, valide « Livrée » ou signale un échec |

## Services et circuit d'une commande

| Service | Circuit |
| --- | --- |
| Lavage + repassage | Laveur → Repasseur |
| Lavage express | Laveur → Repasseur, **prioritaire** |
| Nettoyage à sec | Laveur → Repasseur |
| Repassage seul | **Directement** le repasseur |

```
Déposée → En lavage → En repassage → Prête → Retirée                 (client qui vient)
                          ↑             ├─ En livraison → Livrée      (client livré)
      (repassage seul) ───┘             │       └─ échec → retour à Prête
                                        └─ 30 jours sans retrait → Avertie → 7 jours → Vendue
Annulée : possible avant le retrait, le départ en livraison ou la vente (administrateur)
```

- **Au dépôt**, le client choisit **retrait** ou **livraison**. Livraison : adresse du client proposée,
  frais de livraison ajoutés au total (paramètre, 1 000 FCFA par défaut), notification au livreur **dès le dépôt**.
- Passage à **Prête** → email « commande prête » au client (en cas d'échec d'envoi, notification à l'administrateur) ;
  pour une livraison, le livreur est notifié « Prête à livrer ».
- **Livrée** seulement si tout est payé (le reste peut être payé au livreur).
- **30 jours** après « Prête » sans retrait → email d'avertissement, statut **Avertie**.
- **7 jours** de grâce après l'avertissement → l'administrateur peut marquer la commande **Vendue**.

### Une commande, plusieurs services

Chaque **ligne** de la commande (un type de vêtement × une quantité) porte **son propre service** :
3 chemises en *Lavage + repassage* et 1 robe en *Nettoyage à sec* font une seule commande, un seul ticket.

- **Prix** de la ligne = tarif (vêtement, service) au moment du dépôt (figé ensuite).
- **Date prévue** = date de dépôt + **le plus long délai** des services de la commande.
- **Express** : la commande est prioritaire à l'atelier dès qu'un vêtement est en *Lavage express*.
- **Circuit** : si **tous** les vêtements sont en *Repassage seul*, la commande va directement au repasseur ;
  sinon elle passe d'abord par le laveur (les vêtements « repassage seul » attendent avec le reste).
- Les vêtements ne sont plus modifiables dès que le traitement a commencé (erreur `PR006`).

---

## Technologies

| Élément | Choix |
| --- | --- |
| Langage, plateforme | C#, **.NET 10** |
| Interface | **WPF** (XAML), une seule application pour tous les rôles |
| Base de données | **PostgreSQL 16+**, outil pgAdmin 4 |
| Accès aux données | ADO.NET avec **Npgsql**, requêtes paramétrées |
| Emails | SMTP (ex. Gmail + mot de passe d'application), bibliothèque **MailKit** |
| Mots de passe | PBKDF2-SHA256 avec sel (inclus dans .NET) |
| Outils | Visual Studio 2026, pgAdmin 4, Git / GitHub |

## Structure du dépôt

```
Gestion_Pressing/
├── database/                 Scripts PostgreSQL : 01 création, 02 données de test,
│                             03 migration des reçus signés (bases existantes)
├── src/
│   ├── Pressing.Models/      Classes des tables, énumérations, reçu signé, profils de rôle
│   ├── Pressing.DAL/         Connexion PostgreSQL, requêtes, transactions
│   ├── Pressing.BLL/         Règles de gestion, emails, reçus signés (QR code), recherche
│   └── Pressing.UI/          Application WPF « PressiGest » (projet de démarrage)
├── archive/
│   └── Membre5/              Module de démonstration WebUI du membre 5 (hors de l'application finale)
├── appsettings.example.json  Modèle de configuration (sans mot de passe)
├── Gestion_Pressing.slnx     Solution : les 4 projets de src/
├── .gitignore
└── README.md
```

**Règle d'architecture :** `UI → BLL → DAL → base`. Aucune requête SQL dans les écrans.

---

## Installation (chaque membre)

1. Installer **Visual Studio 2026** (charge « Développement .NET Desktop »), le **SDK .NET 10** et **PostgreSQL 16+** (avec pgAdmin 4).
2. Cloner le dépôt et se placer sur la branche commune :
   ```bash
   git clone https://github.com/joycy15/Gestion_Pressing.git
   cd Gestion_Pressing
   git switch pressing
   ```
3. Dans **pgAdmin** : créer la base `pressing_db`, puis dans son *Query Tool* exécuter dans l'ordre les scripts du dossier `database/`.
4. Copier `appsettings.example.json` en **`src/Pressing.UI/appsettings.json`** et y mettre votre mot de passe PostgreSQL
   (et le mot de passe d'application du compte email). Le serveur SMTP et l'adresse d'envoi se règlent dans l'application (Paramètres).
   **Ce fichier ne va jamais sur GitHub.**
5. Ouvrir `Gestion_Pressing.slnx`, définir **Pressing.UI** comme projet de démarrage, lancer avec **F5**.
   En ligne de commande :
   ```bash
   dotnet build Gestion_Pressing.slnx
   dotnet run --project src/Pressing.UI/Pressing.UI.csproj
   ```
   (`appsettings.json` est copié automatiquement à côté de `PressiGest.exe` s'il est présent dans `src/Pressing.UI/`.)

### Créer l'exécutable (PressiGest.exe)

```powershell
dotnet publish src/Pressing.UI/Pressing.UI.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publication
Copy-Item src\Pressing.UI\appsettings.json publication\
```

Le dossier `publication/` contient `PressiGest.exe` (avec son icône) : il tourne sur un PC Windows 64 bits
**sans installer .NET**. Il faut seulement `appsettings.json` à côté de l'exe et l'accès à la base PostgreSQL.
Le dossier `publication/` n'est jamais envoyé sur GitHub.

### Comptes de test

| Identifiant | Mot de passe | Rôle |
| --- | --- | --- |
| admin | Admin@2026 | Administrateur |
| caissier1 | Caisse@2026 | Caissier |
| laveur1 | Laveur@2026 | Laveur |
| repasseur1 | Repasse@2026 | Repasseur |
| livreur1 | Livre@2026 | Livreur |

À changer avant la démonstration.

---

## Conventions

- **Base de données** : noms en minuscules avec `_` (`id_commande`, `numero_ticket`).
- **C#** : `PascalCase` (`IdCommande`, `NumeroTicket`).
- Statuts et rôles stockés **sans accents** : `Deposee`, `EnLavage`, `EnRepassage`, `Prete`, `Avertie`, `EnLivraison`, `Livree`, `Retiree`, `Vendue`, `Annulee` · `Administrateur`, `Caissier`, `Laveur`, `Repasseur`, `Livreur` · `Retrait`, `Livraison`.
- Montants en **FCFA**, nombres entiers.

## Répartition du travail

| Membre | Partie |
| --- | --- |
| Membre 1 (Joycy) | Base de données, Pressing.Models, Pressing.DAL |
| Membre 2 | Connexion, menu par rôle, utilisateurs, services et tarifs, paramètres, tableau de bord |
| Membre 3 | Clients, nouveau dépôt, paiement au dépôt, ticket |
| Membre 4 | Écrans Lavage, Repassage et Livraisons, liste des commandes, historique, annulation |
| Membre 5 | Retrait, emails (MailKit), notifications, avertissements et ventes |

## Travailler avec Git

- Branche commune : **`pressing`**. On ne travaille jamais directement dessus.
- Chacun crée sa branche à partir de `pressing` :
  ```bash
  git fetch
  git switch -c votreprenom origin/pressing
  ```
- Avant de commencer : `git pull origin pressing`.
- Commits courts et clairs : `git commit -m "Ajout de la recherche client"`.
- Pour partager : `git push`, puis **Pull Request `votreprenom` → `pressing`** sur GitHub.
- Ne jamais envoyer `appsettings.json`, `bin/`, `obj/`, `.vs/`.


## Reçu signé numériquement (QR code)

Chaque reçu imprimé porte un **QR code signé** (ECDSA P-256 / SHA-256).

- Le QR contient : ticket, date d'émission, total, payé, nombre d'articles, employé, empreinte de clé et **signature**.
- La **clé privée** reste sur le poste : `%LOCALAPPDATA%\PressiGest\signature.key` (créée au premier reçu, à ne jamais copier sur GitHub).
- La **clé publique** est publiée dans la table `cle_signature` : tous les postes peuvent vérifier.
- Menu **COMPTOIR → Vérifier un reçu** : scannez le QR (lecteur USB) ou collez son texte → verdict *authentique / modifié / falsifié*.
- Base existante : exécuter `database/03_migration_recu_signe.sql` une fois. Package ajouté : QRCoder 1.6.0 (automatique via `dotnet build`).

## Architecture orientée objet (module reçus)

`Pressing.BLL/Recus` : interfaces `ISignataire`, `IVerificateurSignature`, `IRegistreCles`, `IGenerateurQr` ; implémentations interchangeables ; `RecuService` reçoit ses dépendances par le constructeur (injection) ; `Fabrique` est la seule classe qui assemble les pièces. Les données (`DonneesRecu`, `RecuSigne`) sont immuables.

### Principes POO appliqués

| Principe | Où |
|---|---|
| Abstraction / interfaces | `Pressing.BLL/Recus/Abstractions.cs` |
| Injection de dépendances | `RecuService` (constructeur), assemblé par `Fabrique` |
| Héritage + polymorphisme | `ProfilRole` → `ProfilAdministrateur`, `ProfilCaissier`… ; `GabaritEmail` → `GabaritPret`, `GabaritAvertissement` |
| Encapsulation | `DonneesRecu`/`RecuSigne` immuables ; règles de statut dans `Commande` (`PeutEtreAnnulee`, `ModeRecuperationModifiable`) |
| Responsabilité unique | UI → BLL → DAL ; les gabarits d'email ne lisent pas la base |
