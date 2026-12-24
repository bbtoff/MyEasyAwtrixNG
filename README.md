<p align="center">
  <img src="images/banniere.gif" alt="Une horloge à LED qui enchaîne une Formule 1, un feu de camp, un cheval au galop, l'heure à volets, une voiture-fusée et une licorne" width="100%">
</p>

<p align="center">
  <b>L'appli Windows qui rend les horloges AWTRIX NG amusantes pour tout le monde.</b><br>
  On la lance, elle trouve l'horloge, on choisit ce qu'elle affiche. C'est tout.
</p>

<p align="center">
  <a href="../../releases/latest"><b>⬇️ Télécharger l'appli</b></a> &nbsp;·&nbsp;
  <a href="#-la-vidéo"><b>Voir la vidéo</b></a> &nbsp;·&nbsp;
  <a href="#-premiers-pas">Premiers pas</a> &nbsp;·&nbsp;
  <a href="#-tout-ce-quelle-sait-faire">Tout ce qu'elle sait faire</a> &nbsp;·&nbsp;
  <a href="#-pour-les-curieux">Pour les curieux</a> &nbsp;·&nbsp;
  <a href="#-un-exemple--les-horloges-damaury-et-de-camille">Un exemple</a>
</p>

---

## 🎬 La vidéo

https://github.com/user-attachments/assets/4da25bc8-59e5-44f5-a209-01be8968178d

<p align="center"><sub>47 secondes, en musique : pense à activer le son.</sub></p>

## 🎁 L'histoire

Deux horloges à LED, deux cadeaux : une pour **Amaury**, fan de Formule 1, de l'ESTAC et de Rocket League, et une pour **Camille**, qui adore les chevaux. Les horloges tournent sous **AWTRIX NG**, très complet mais un peu intimidant. Cette appli ne garde que le plaisir : **choisir ce qui s'affiche**, sans jamais toucher au Wi-Fi ni aux réglages importants.

<p align="center">
  <img src="images/univers.gif" alt="À gauche, trois horloges : Formule 1, ESTAC et Rocket League. À droite, trois horloges : cheval au galop, saut d'obstacles et licorne" width="100%">
</p>

## ✨ L'appli en images

<p align="center">
  <img src="images/visite.gif" alt="Visite animée des principales pages de l'appli" width="88%">
</p>

## 🕒 Des horloges qui ont du caractère

Quatorze modèles prêts à l'emploi, à personnaliser : chiffres, couleurs, fond, secondes et mouvement.

<p align="center">
  <img src="images/horloges.gif" alt="Quatorze modèles d'horloges animés, dont le panneau à volets, la F1 et le cheval qui passent" width="88%">
</p>

## 🌈 Dix-huit effets lumineux

À afficher seuls ou derrière l'heure, avec dix palettes de couleurs et trois vitesses.

<p align="center">
  <img src="images/effets.gif" alt="Dix-huit effets lumineux animés, du feu de camp à la pluie de code" width="88%">
</p>

## 🚀 Tout ce qu'elle sait faire

| | |
|---|---|
| 🔎 **Trouver l'horloge** | Elle cherche toute seule sur le réseau et rouvre la dernière utilisée. |
| 🖼️ **Ajouter des animations** | GIF, photos et vidéos convertis à la taille de l'écran, recherche intégrée, liens YouTube ou TikTok. |
| ✏️ **Dessiner** | Un petit atelier image par image pour créer ses propres animations. |
| 💬 **Envoyer un message** | Avec icônes animées, défilement, fondu et autres effets. |
| ⏳ **Créer un écran** | Icône et heure, date, météo, compte à rebours, minuteur… |
| 🏆 **Suivre les résultats** | Les matchs de son équipe et le podium des Grands Prix, même ordinateur éteint. |
| 🌙 **Programmer** | Lumière douce la nuit, réveil en douceur, écran éteint, messages à heure fixe. |
| ↩️ **Revenir en arrière** | Une copie avant chaque changement, un bouton « Annuler » et « Remettre comme au départ ». |

## 👟 Premiers pas

1. Télécharge **MyEasyAwtrixNG** depuis la [dernière version](../../releases/latest). C'est un seul fichier, rien à installer.
2. Double-clique dessus. Windows peut afficher un avertissement, car l'appli n'est pas signée : « Informations complémentaires », puis « Exécuter quand même ».
3. Ton horloge doit tourner sous **AWTRIX NG**. L'ordinateur et l'horloge doivent être sur le même réseau. Choisis ton horloge et amuse-toi !

### 📶 L'horloge change de maison ?

Elle affiche **AP MODE** et attend qu'on lui donne le nouveau Wi-Fi. Une fiche à imprimer explique tout, étape par étape et en images : **[les fiches Wi-Fi d'Amaury et de Camille (PDF)](fiches/Fiches-Wi-Fi-Amaury-et-Camille.pdf)**. Pour une autre horloge, les étapes sont les mêmes, seul le nom du réseau à rejoindre change.

> [!TIP]
> Une bêtise ? Le bouton **Annuler** est toujours en haut à droite, et l'onglet **Sauvegardes** permet de tout **remettre comme au départ** en un clic.

## 🔧 Pour les curieux

**Il faut** Windows 10 ou 11 et une horloge qui tourne sous **AWTRIX NG**. C'est la seule condition : le modèle d'horloge n'a pas d'importance, l'appli lit elle-même la taille de l'écran.

**Compiler** ne demande rien à installer, le compilateur fourni avec Windows suffit :

```bat
src\compiler.cmd
```

| Dossier | Contenu |
|---|---|
| [`src/`](src) | Le code de l'appli (C#, WPF) |
| [`src/base/`](src/base) | L'état de départ de chaque horloge, intégré à l'appli |
| [`images/`](images) | Les animations de cette page |
| [`video/`](video) | Les deux vidéos |
| [`fiches/`](fiches) | Les fiches Wi-Fi à imprimer |

- **Tout vit dans l'horloge.** L'appli y dépose de petits programmes Berry : horloges, programmation et résultats continuent sans l'ordinateur.
- **L'état de départ est retrouvé par le nom de l'horloge** (`AwtrixNG-Amaury`, `AwtrixNG-Camille`). Pour une autre horloge, on le choisit dans l'onglet Sauvegardes.
- **Les résultats** viennent d'ESPN et de Jolpica, des services gratuits qui peuvent avoir du retard ou s'arrêter un jour.
- **Les vidéos en ligne** utilisent un outil libre, téléchargé seulement si on l'active.

## 💝 Un exemple : les horloges d'Amaury et de Camille

Voilà ce que ça donne une fois les deux horloges préparées, chacune à l'image de la personne qui la reçoit.

https://github.com/user-attachments/assets/79fc1e0e-9c80-4983-b560-d5efdc10d149

---

<p align="center">
  <sub>Projet familial, sans lien avec AWTRIX, la Formule 1, l'ESTAC ou Rocket League.<br>Fait avec ❤️ pour Amaury et Camille.</sub>
</p>

<p align="center"><img src="images/pomme.gif" alt="Un cheval qui réclame une friandise" width="300"></p>
