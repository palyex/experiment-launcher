// Les jeux publiés dans le launcher : ce qui change de l'un à l'autre au moment de l'envoi.
module.exports = {
  experiment09: { nom: 'EXPERIMENT 09', prefixe: 'jeu-', manifeste: 'docs/jeu.json', suivi: 'jeu.yml', exe: /^experiment.*\.exe$/i, exige: /\.pck$/i, manque: 'Il manque les fichiers .pck' },
  // Un jeu Unity contient beaucoup de petits fichiers : ils partent regroupés dans un lot.
  'ai-industry': { nom: 'AI INDUSTRY', prefixe: 'ai-industry-', manifeste: 'docs/ai-industry.json', suivi: 'ai-industry.yml', exe: /^AI INDUSTRY\.exe$/i, exige: /_Data\/globalgamemanagers$/i, manque: 'Il manque le dossier AI INDUSTRY_Data', lot: true, page: 'AI-Industry/Publication/page.json' }
}
