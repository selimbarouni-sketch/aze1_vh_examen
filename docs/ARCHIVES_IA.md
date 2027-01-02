# Archives & IA — application Windows

Cette branche porte dans le client Windows le même écran « Archives & IA » et les mêmes fonctions Firebase que l'application Web.

- Archives Firestore privées par UID : les deux applications doivent utiliser le même compte Firebase.
- Sauvegarde cloud automatique après deux minutes de stabilité et sauvegarde manuelle.
- Consultation de l'historique, copie de sécurité avant restauration et confirmation explicite.
- Assistant Gemini côté serveur ; contexte envoyé agrégé et sans noms d'élèves/enseignants.
- Clé Gemini conservée dans Firebase Functions Secrets, jamais dans le client.

Avant activation IA :
```bash
firebase functions:secrets:set GEMINI_API_KEY
firebase deploy --only functions
```

La fonction backend et les clients Web/Windows doivent être déployés sur le même projet Firebase et utiliser la même région (`europe-west1`).
