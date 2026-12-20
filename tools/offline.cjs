'use strict';

// One independent practice file with no external script, style or image requests.
const fs = require('node:fs');
const path = require('node:path');
const {createHash} = require('node:crypto');
const root = path.resolve(__dirname, '..');
const read = p => fs.readFileSync(path.join(root, 'docs', p), 'utf8').replace(/\r\n/g, '\n');
const hash = body => "'sha256-" + createHash('sha256').update(body).digest('base64') + "'";
const css = read('play.css');
const js = read('play.js');
if (/<\/(style|script)/i.test(css + js)) throw new Error('Unexpected inline boundary');
const html = read('index.html')
  .replace("style-src 'self'", 'style-src ' + hash(css))
  .replace("script-src 'self'", 'script-src ' + hash(js))
  .replace('<link rel="stylesheet" href="play.css">', () => '<style>' + css + '</style>')
  .replace('<script defer src="play.js"></script>', '')
  .replace(/"(art\/[a-zA-Z0-9]+\.(png|jpg))"/g, (_, file, extension) => {
    const type = extension === 'png' ? 'png' : 'jpeg';
    const data = fs.readFileSync(path.join(root, 'docs', file)).toString('base64');
    return '"data:image/' + type + ';base64,' + data + '"';
  })
  .replace('</body>', () => '<script>' + js + '</script>\n</body>');
if (/<(?:script|img)\b[^>]*?\bsrc="(?!data:)|<link .*?href="(?!data:)/i.test(html))
  throw new Error('Offline file refers to external assets');
fs.mkdirSync(path.join(root, 'build'), {recursive:true});
fs.writeFileSync(path.join(root, 'build', 'CueReplay-Practice.html'), html);
console.log('Built offline practice page (' + Buffer.byteLength(html) + ' bytes)');
