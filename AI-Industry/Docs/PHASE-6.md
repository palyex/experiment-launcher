# Déménager et tirer ses câbles (version 0.6.0)

![L'entrepôt](captures/entrepot.jpg)

Rien de nouveau à installer. Votre partie est conservée.

## Ce que vous pouvez vérifier

1. **Brancher soi-même** : fixez un câble au PC. L'autre bout reste dans votre main : visez une prise murale, ou la box pour
   internet, et appuyez sur **E**. Le HUD indique la longueur qui reste.
2. **Débrancher** : visez la prise, **E**. Sans prise en vue, **E** lâche le câble par terre.
3. **Déplacer un PC, même allumé** : visez-le, **R**. Ses câbles le suivent. Trop loin, la fiche sort et le PC s'arrête.
4. **Déplacer le ventilateur** : visez-le, **R**, puis reposez-le comme un PC.
5. **Un seul ordinateur utilisable** : celui du bureau. Les PC montés calculent pour l'IA ; **F** ouvre leur fiche.
6. **L'électricien** : dans l'application Énergie, payez une installation plus puissante ou une prise de plus. Il arrive en
   camionnette et les travaux durent quelques secondes.
7. **Déménager** : ouvrez l'application Immobilier, achetez le garage et emménagez. Vos PC arrivent déjà branchés.

**F1** donne de l'argent et des niveaux pour essayer tout de suite.

## Les locaux

| Local | Prix | Prises | Ce qui change |
|---|---|---|---|
| Chambre | | 2, jusqu'à 4 | Le départ |
| Garage | 6 000 € | 4, jusqu'à 6 | Portail, établi, 8 composants débloqués |
| Entrepôt | 48 000 € | 8, jusqu'à 12 | Grand volume, 3 climatiseurs |
| Centre de données | 240 000 € | 12, jusqu'à 20 | Façade vitrée, bornes centrales |

On passe d'un local au suivant. L'installation électrique, les prises ajoutées, le ventilateur et les climatiseurs restent
dans l'ancien ; les PC, les pièces rangées et l'IA viennent avec vous. Ces chiffres sont à régler en jouant.

## Pas encore là

Les nouveaux composants, l'extérieur refait, la météo, la personnalisation et le multijoueur : voir la
[feuille de route](ARCHITECTURE.md#4-feuille-de-route).

## Ce qui a changé dans la scène `Jeu`

Tout est relié par le menu **AI Industry → Reconstruire la chambre**, qui construit maintenant les quatre locaux.

| GameObject | Composants | Références dans l'Inspector |
|---|---|---|
| `Espace_<local>` | `PlayerSpaceView` | Premises, Spawn Point, Computer Spots, Occupied, Vacant |
| `PC` (prefab) | `MachineView`, deux `CordView` | Place, Chassis, Slots, Cables, Power Cord, Network Cord |
| Prises et box | `SocketView` | Socket Id, Kind, Plug Point, Ports, Extra Rank |
| `Ventilateur` | `EquipmentView`, `DeviceView` | Held At, On Floor |
| `Portail` | `ShutterDeviceVisual`, `DeviceView` | Slats, Body, Slat Height, Opening |

## Modifier sans tout casser

- **Prix, prises et puissance des locaux** : `Scripts/Core/Espaces` et `Scripts/Core/Energie/EnergyCatalog.cs`.
- **Souplesse et poids des câbles** : les constantes en haut de `Scripts/Gameplay/Materiel/CordView.cs`.
- **Décor d'un local** : `Scripts/Editor/GarageBuilder.cs`, `WarehouseBuilder.cs`, `DataCenterBuilder.cs`.
