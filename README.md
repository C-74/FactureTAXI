# TAXI Facturation & Proximiti 🚕

> Une application de bureau moderne, performante et simplifiée pour la gestion des factures et le suivi des courses de taxi (Module Proximiti). Conçue spécifiquement pour remplacer les feuilles Excel complexes et automatiser l'édition de documents PDF professionnels.

---

## 📸 Présentation

L'application intègre une interface moderne et épurée au thème sombre/ardoise, structurée autour de 3 fonctionnalités principales :

1. **Éditeur de Facture** : Saisie et modification rapide de trajets avec calcul automatique des montants H.T, T.V.A et T.T.C.
2. **Compteur de Courses (Module Proximiti)** : Fiche de pointage des trajets scolaires ou réguliers avec gestion de la prise en charge (Présent/Absent) et résumé automatique.
3. **Paramètres avancés** : Gestion de votre profil d'entreprise, annuaire de vos clients et catalogue de vos services réguliers.

---

## ✨ Fonctionnalités clés

- **📈 Numérotation automatique `YY-NNNN`** : Les factures sont automatiquement incrémentées à chaque création (ex: `26-0001`, `26-0002` pour l'année 2026), tout en restant modifiables manuellement.
- **🎓 Support multi-élèves** : Ajout d'élèves multiples sous forme de "chips" interactifs sur une seule facture de transport scolaire.
- **⚡ Zéro configuration au démarrage** : Un écran de chargement (Splash Screen) animé initialise et vérifie la base de données automatiquement à l'ouverture.
- **🛡️ Sécurité & Validations** : Nettoyage automatique des espaces et vérification robuste des données sensibles (format d'email, longueur de SIRET à 14 chiffres, validité de l'IBAN/BIC et des numéros de téléphone).
- **🖨️ Export PDF de haute qualité** : Vos documents sont exportés en PDF au pixel près, avec des styles professionnels soignés (unification des informations légales et bancaires en pied de page sur tous les types de fichiers).

---

## 🛠️ Stack technique

- **Framework IHM** : WPF (.NET 10.0-windows)
- **Base de données** : SQLite (via `Microsoft.Data.Sqlite`) pour un stockage 100% local, léger et privé.
- **Micro-ORM** : Dapper pour des performances d'écriture et de lecture maximales.
- **Moteur PDF** : QuestPDF pour une mise en page fluide et moderne.
- **Architecture** : MVVM structuré avec `CommunityToolkit.Mvvm`.

---

## 🚀 Démarrage rapide

### Prérequis
- [SDK .NET 10.0](https://dotnet.microsoft.com/download/dotnet/10.0)
- Visual Studio 2022 (avec la charge de travail *Développement de bureau .NET*)

### Exécuter le projet
1. Clonez ou téléchargez le dépôt.
2. Ouvrez le fichier de solution `FactureTAXI.slnx` dans Visual Studio.
3. Appuyez sur **`F5`** (ou cliquez sur le bouton *Démarrer* vert).

*Note : La base de données locale `FactureTAXI.db` est créée et initialisée automatiquement au tout premier démarrage de l'application à la racine de votre dossier.*

---

## 📦 Distribution (Générer le fichier `.exe` autonome)

Pour distribuer le logiciel à un utilisateur final sans qu'il n'ait besoin d'installer .NET ou des dépendances, générez un exécutable unique et autonome :

```powershell
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:PublishReadyToRun=true -p:IncludeNativeLibrariesForSelfExtract=true
```

Le fichier `.exe` prêt à être partagé sera disponible dans le dossier :
`bin\Release\net10.0-windows\win-x64\publish\`
