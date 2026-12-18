# Documentation - Endpoints Modèle Véhicule

## Overview
Ces endpoints permettent de générer et télécharger un fichier modèle Excel pour les informations de véhicules.

## Endpoints

### 1️⃣ Générer un modèle depuis une police Oracle

**Endpoint:** `POST /api/ask/flotte/file`

**Authentification:** Requise (`Authorization: Bearer {token}`)

**Description:** 
- Récupère les données des véhicules depuis la base de données Oracle
- Crée un fichier Excel avec les données extraites
- Sauvegarde le fichier sur le serveur dans `wwwroot/uploads/modeles-vehicules/`
- Retourne un lien de téléchargement JSON

**Requête (JSON Body):**
```json
{
  "numPolice": "123456789",
  "numAvenant": "0",
  "codeIntermediaire": "INT001"
}
```

**Réponse (200 OK):**
```json
{
  "success": true,
  "fileName": "Modele_Vehicule_20250115_143025.xlsx",
  "downloadUrl": "http://localhost:5039/api/ask/vehicule-modele/download-file/Modele_Vehicule_20250115_143025.xlsx",
  "message": "Fichier modèle généré avec succès (3 véhicule(s))",
  "createdAt": "2025-01-15T14:30:25Z"
}
```

**Erreurs:**
- `400` - Données manquantes ou invalides
- `404` - Aucune police trouvée
- `500` - Erreur serveur

---

### 2️⃣ Générer un modèle vierge (sans données)

**Endpoint:** `GET /api/ask/vehicule-modele/download-template`

**Authentification:** Requise (`Authorization: Bearer {token}`)

**Description:** 
- Génère un fichier Excel vierge avec 27 colonnes de spécifications automobiles
- Sauvegarde le fichier sur le serveur dans `wwwroot/uploads/modeles-vehicules/`
- Retourne un lien de téléchargement JSON
- Contient 10 lignes vides pré-formatées

**Réponse (200 OK):**
```json
{
  "success": true,
  "fileName": "Modele_Vehicule_20250115_144000.xlsx",
  "downloadUrl": "http://localhost:5039/api/ask/vehicule-modele/download-file/Modele_Vehicule_20250115_144000.xlsx",
  "message": "Fichier modèle généré avec succès",
  "createdAt": "2025-01-15T14:40:00Z"
}
```

---

### 3️⃣ Télécharger le fichier

**Endpoint:** `GET /api/ask/vehicule-modele/download-file/{fileName}`

**Authentification:** Requise (`Authorization: Bearer {token}`)

**Paramètres:**
- `fileName` (string, requis) - Nom du fichier retourné par les endpoints 1 ou 2

**Description:**
- Télécharge le fichier Excel depuis le serveur
- Valide le nom du fichier pour prévenir les accès non autorisés
- Retourne le fichier en format `.xlsx`

**Réponse (200 OK):**
- Fichier binaire `.xlsx` prêt au téléchargement
- En-têtes HTTP :
  - `Content-Type: application/vnd.openxmlformats-officedocument.spreadsheetml.sheet`
  - `Content-Disposition: attachment; filename="Modele_Vehicule_*.xlsx"`

**Erreurs:**
- `400` - Nom de fichier invalide ou non trouvé
- `403` - Accès non autorisé (fichier hors du répertoire)
- `404` - Fichier n'existe pas
- `500` - Erreur serveur

---

## Champs disponibles en Excel

Le modèle Excel contient les 27 colonnes suivantes :

| # | Colonne | Type | Description |
|---|---------|------|-------------|
| 1 | Numéro d'immatriculation | Texte | CD-123-AB |
| 2 | Numéro de châssis | Texte | VF7PU9502F1234567 |
| 3 | Marque | Texte | Peugeot, Toyota, etc. |
| 4 | Modèle | Texte | 307, Corolla, etc. |
| 5 | Type de véhicule | Texte | VP (Voiture Particulière), PL (Poids Lourd), etc. |
| 6 | Genre du véhicule | Texte | Voiture particulière, Fourgon, etc. |
| 7 | Catégorie du véhicule | Texte | M1, N1, N2, etc. |
| 8 | Énergie | Texte | Essence, Diesel, Électrique, Hybride |
| 9 | Usage | Texte | Privé, Commercial, etc. |
| 10 | Ville de circulation | Texte | Zone de transport (depuis matrice EDI) |
| 11 | Puissance fiscale (CV) | Nombre | 7, 9, 12, etc. |
| 12 | Cylindrée (cm3) | Nombre | 1587, 2000, etc. |
| 13 | Nombre de places | Nombre | 5, 7, etc. |
| 14 | Poids à vide (tonnes) | Nombre décimal | 1.130, 2.5, etc. |
| 15 | Charge utile (tonnes) | Nombre décimal | 0.5, 1.0, etc. |
| 16 | PTAC (tonnes) | Nombre décimal | 1.630, 3.5, etc. |
| 17 | Date de première mise en circulation | Date | 2015-06-15 |
| 18 | Année de fabrication | Nombre | 2015, 2020, etc. |
| 19 | Valeur à neuf | Nombre décimal | 15000, 25000, etc. |
| 20 | Valeur vénale | Nombre décimal | 5000, 10000, etc. |
| 21 | Équipé GPS | Booléen | (à remplir) |
| 22 | Avec remorque | Booléen | (à remplir) |
| 23 | Tracteur routier | Booléen | (à remplir) |
| 24 | Kilométrage | Nombre | (à remplir) |
| 25 | Nombre de cartes | Nombre | (à remplir) |
| 26 | Double commande | Booléen | (à remplir) |
| 27 | Tandem | Booléen | (à remplir) |

---

## Flux d'utilisation

### Pour une police existante (avec données Oracle)
```
Client                                  Serveur
  |                                       |
  |--POST /flotte/file                   |
  |   {numPolice, numAvenant, ...}  ---->|
  |                                       | 1. Récupère données Oracle
  |                                       | 2. Crée Excel avec données
  |                                       | 3. Sauvegarde fichier
  |<--JSON {downloadUrl}===============--|
  |                                       |
  | (Utilisateur clique lien)             |
  |                                       |
  |--GET /download-file/{fileName}------>|
  |                                       | Retourne fichier
  |<--Fichier .xlsx binary================|
  |                                       |
```

### Pour un modèle vierge (sans données)
```
Client                                  Serveur
  |                                       |
  |--GET /download-template           --->|
  |                                       | 1. Crée Excel vierge
  |                                       | 2. Ajoute 10 lignes vides
  |                                       | 3. Sauvegarde fichier
  |<--JSON {downloadUrl}===============--|
  |                                       |
  |--GET /download-file/{fileName}------>|
  |                                       | Retourne fichier
  |<--Fichier .xlsx binary================|
  |                                       |
```

---

## Sécurité

✅ **Mesures de sécurité implémentées:**

1. **Authentification obligatoire** - Token JWT requis pour tous les endpoints
2. **Validation des noms de fichiers** - Prévient les path traversal attacks
   - Les caractères `..`, `/`, `\` sont rejetés
   - Vérification que le fichier est dans le répertoire autorisé
3. **Logging** - Toutes les opérations sont enregistrées
4. **Gestion des erreurs** - Messages d'erreur appropriés
5. **Validation des paramètres Oracle** - Les paramètres sont échappés

---

## Répertoire de stockage

Les fichiers sont stockés dans : `wwwroot/uploads/modeles-vehicules/`

Le répertoire est créé automatiquement s'il n'existe pas.

---

## Exemple d'utilisation avec cURL

### 1. Générer un modèle depuis une police
```bash
curl -X POST "http://localhost:5039/api/ask/flotte/file" \
  -H "Authorization: Bearer YOUR_TOKEN" \
  -H "Content-Type: application/json" \
  -d '{
    "numPolice": "123456789",
    "numAvenant": "0",
    "codeIntermediaire": "INT001"
  }'
```

### 2. Télécharger le fichier
```bash
curl -X GET "http://localhost:5039/api/ask/vehicule-modele/download-file/Modele_Vehicule_20250115_143025.xlsx" \
  -H "Authorization: Bearer YOUR_TOKEN" \
  -o Modele_Vehicule.xlsx
```

### 3. Générer un modèle vierge
```bash
curl -X GET "http://localhost:5039/api/ask/vehicule-modele/download-template" \
  -H "Authorization: Bearer YOUR_TOKEN" \
  -H "Accept: application/json"
```

---

## Points à noter

- 📁 Les fichiers Excel contiennent 10 lignes vides pré-formatées pour l'entrée de données
- 🎨 Les en-têtes sont formatés en **gras** avec fond gris clair
- 📐 Les largeurs de colonnes sont ajustées automatiquement
- 🕐 Le nom du fichier inclut un timestamp pour éviter les conflits
- 🔒 Les fichiers restent stockés sur le serveur après le téléchargement
- 🗑️ Un système de nettoyage peut être ajouté pour supprimer les anciens fichiers
- 📊 Les données Oracle sont mappées automatiquement aux colonnes Excel

---
