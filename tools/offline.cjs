'use strict';

// One independent practice file with no external script, style or image requests.
const fs = require('node:fs');
const path = require('node:path');
const {createHash} = require('node:crypto');
const root = path.resolve(__dirname, '..');
const read = p => fs.readFileSync(path.join(root, 'docs', p), 'utf8').replace(/\r\n/g, '\n');
const hash = body => "'sha256-" + createHash('sha256').update(body).digest('base64') + "'";
function asset(file) {
  const types = {jpg:'image/jpeg',png:'image/png',webp:'image/webp',woff2:'font/woff2'};
  const type = types[file.split('.').pop()];
  if (!type || !/^(art|type)\/[a-zA-Z0-9-]+\.[a-z0-9]+$/.test(file))
    throw new Error('Unknown practice asset ' + file);
  const data = fs.readFileSync(path.join(root, 'docs', file)).toString('base64');
  return 'data:' + type + ';base64,' + data;
}
const css = read('play.css').replace(/url\("([^"]+)"\)/g, (_, file) => 'url("' + asset(file) + '")');
if (/url\((?!"data:)/.test(css)) throw new Error('Offline CSS has an external reference');
const credits = read('type/Outfit-OFL.txt');
if (credits.includes('-->')) throw new Error('Invalid license comment');
const js = read('play.js');
if (/<\/(style|script)/i.test(css + js)) throw new Error('Unexpected inline boundary');
const html = read('index.html')
  .replace(/  <meta (?:property="og:|name="twitter:)[^\n]+\n/g, '')
  .replace("font-src 'self' data:", 'font-src data:')
  .replace("img-src 'self' data:", 'img-src data:')
  .replace('</head>', () => '<!-- Bundled Outfit font\n' + credits + '\n-->\n</head>')
  .replace("style-src 'self'", 'style-src ' + hash(css))
  .replace("script-src 'self'", 'script-src ' + hash(js))
  .replace('<link rel="stylesheet" href="play.css">', () => '<style>' + css + '</style>')
  .replace('<script defer src="play.js"></script>', '')
  .replace(/href="steps-(en|zh)\.html">[^<]+<svg/g, (_, lang) => {
    const bytes = Buffer.from(read('steps-'+lang+'.html')).toString('base64');
    const label = lang==='zh' ? '保存三步示例' : 'Save the three-step guide';
    return 'download="CueReplay-Steps-'+lang+'.html" href="data:text/html;charset=utf-8;base64,'+bytes+'">'+label+'<svg';
  })
  .replace(/"(art\/[a-zA-Z0-9-]+\.(png|jpg|webp))"/g, (_, file) => '"' + asset(file) + '"')
  .replace('</body>', () => '<script>' + js + '</script>\n</body>');
if (/<(?:script|img)\b[^>]*?\bsrc="(?!data:)|<link .*?href="(?!data:)/i.test(html))
  throw new Error('Offline file refers to external assets');
fs.mkdirSync(path.join(root, 'build'), {recursive:true});
fs.writeFileSync(path.join(root, 'build', 'CueReplay-Practice.html'), html);
console.log('Built offline practice page (' + Buffer.byteLength(html) + ' bytes)');
