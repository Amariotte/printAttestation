# Service de Modèle Véhicule - Guide Rapide

## 🚀 Démarrage rapide

### Étape 1 : Générer un modèle depuis une police Oracle

**Faire une requête POST :**
```
POST /api/ask/flotte/file
```

**Corps de la requête :**
```json
{
  "numPolice": "123456789",
  "numAvenant": "0",
  "codeIntermediaire": "INT001"
}
```

**Réponse :**
```json
{
  "success": true,
  "fileName": "Modele_Vehicule_20250115_143025.xlsx",
  "downloadUrl": "http://localhost:5039/api/ask/vehicule-modele/download-file/Modele_Vehicule_20250115_143025.xlsx",
  "message": "Fichier modèle généré avec succès (3 véhicule(s))",
  "createdAt": "2025-01-15T14:30:25Z"
}
```

### Étape 2 : Télécharger le fichier en cliquant sur le lien

Utilisez l'URL dans `downloadUrl` pour télécharger le fichier Excel.

---

## 📂 Fichiers créés/modifiés

| Fichier | Rôle |
|---------|------|
| `Controllers/askController.cs` | 2 endpoints modifiés + 1 nouveau |
| `Dtos/Response/FileDownloadLinkDto.cs` | DTO pour la réponse |
| `wwwroot/uploads/modeles-vehicules/` | Dossier de stockage (créé auto) |
| `InteroperabiliteProject.http` | Exemples de test |
| `DOCUMENTATION_MODELE_VEHICULE.md` | Documentation complète |

---

## 🔗 Les trois endpoints

### Endpoint 1 : Générer depuis Oracle (avec données)
```
POST /api/ask/flotte/file
Body: {numPolice, numAvenant, codeIntermediaire}
Response: JSON avec downloadUrl + données extraites
```

### Endpoint 2 : Générer modèle vierge (sans données)
```
GET /api/ask/vehicule-modele/download-template
Response: JSON avec downloadUrl + 10 lignes vides
```

### Endpoint 3 : Télécharger le fichier
```
GET /api/ask/vehicule-modele/download-file/{fileName}
Response: Fichier Excel binaire
```

---

## ✨ Avantages de cette approche

✅ Lien de téléchargement JSON retourné au client  
✅ Fichier sauvegardé sur le serveur  
✅ Client peut télécharger à tout moment via le lien  
✅ Données récupérées directement depuis Oracle  
✅ Sécurité : validation des noms de fichier  
✅ Logging : traçabilité complète  
✅ Gestion d'erreurs : messages clairs  

---

## 🧪 Test avec Postman/VS Code REST

Dans le fichier `InteroperabiliteProject.http`, vous avez :

### Pour extraire les données d'une police
```
POST {{InteroperabiliteProject_HostAddress}}/api/ask/flotte/file
Authorization: Bearer YOUR_TOKEN_HERE
Content-Type: application/json

{
  "numPolice": "123456789",
  "numAvenant": "0",
  "codeIntermediaire": "INT001"
}
```

### Pour avoir un modèle vierge
```
GET {{InteroperabiliteProject_HostAddress}}/api/ask/vehicule-modele/download-template
Authorization: Bearer YOUR_TOKEN_HERE
Accept: application/json
```

Cliquez sur "Send" pour tester !

---

## 📝 Exemple de réponse

```json
{
  "success": true,
  "fileName": "Modele_Vehicule_20250115_143025.xlsx",
  "downloadUrl": "http://localhost:5039/api/ask/vehicule-modele/download-file/Modele_Vehicule_20250115_143025.xlsx",
  "message": "Fichier modèle généré avec succès (5 véhicule(s))",
  "createdAt": "2025-01-15T14:30:25.123456Z"
}
```

---

## 🔄 Flux complet

```
1. Client envoie une requête POST avec numPolice
                ↓
2. Serveur récupère les données d'Oracle
                ↓
3. Serveur crée un fichier Excel avec les données
                ↓
4. Serveur sauvegarde le fichier sur le disque
                ↓
5. Serveur retourne un lien JSON
                ↓
6. Client clique sur le lien pour télécharger
                ↓
7. Serveur retourne le fichier binaire
```

---
