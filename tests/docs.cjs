'use strict';

// Fast, offline release checks shared by the Windows bundle and the site.
const fs=require('node:fs');
const {createHash}=require('node:crypto');
const path=require('node:path');
const assert=require('node:assert/strict');
const root=path.resolve(__dirname,'..');
const read=name=>fs.readFileSync(path.join(root,name),'utf8');
const docs=['README.md','README.zh-CN.md','SECURITY.md','CONTRIBUTING.md','DESIGN.md','docs/index.html','docs/play.css',
  ...fs.readdirSync(path.join(root,'docs')).filter(n=>n.endsWith('.md')).map(n=>'docs/'+n)];
const version=read('src/Program.cs').match(/AssemblyVersion\("(\d+\.\d+\.\d+)\.0"\)/)[1];
const site=read('docs/index.html');
const js=read('docs/play.js');
const files=new Set();
let links=0;
assert(read('src/Program.cs').includes('AssemblyFileVersion("'+version+'.0")'));
assert(read('src/app.manifest').includes('assemblyIdentity version="'+version+'.0"'));
assert(read('START-HERE.txt').split(/\r?\n/)[0].includes('CueReplay '+version));
for (const file of ['README.md','README.zh-CN.md','docs/index.html','docs/play.js','tools/posters.cjs'])
  assert(read(file).includes('v'+version),'Check version in '+file);

function validate(from,url) {
  if (/^https:\/\//i.test(url)) return;
  if (url.startsWith('#') && from.endsWith('.md')) url=path.basename(from)+url;
  if (url.startsWith('#')) {
    assert(read(from).includes('id="'+url.slice(1)+'"'),'Missing element '+from+url);
    return;
  }
  const [file,fragment]=url.split('#');
  const name=path.resolve(root,path.dirname(from),decodeURIComponent(file));
  const local=path.relative(root,name);
  assert(!local.startsWith('..')&&!path.isAbsolute(local)&&fs.existsSync(name),from+' links to '+url);
  files.add(local);
  if (fragment) {
    const headings=read(local).split(/\r?\n/).filter(l=>l.startsWith('#')).map(h=>
      h.replace(/^#+\s+/,'').trim().toLowerCase().replace(/[^\p{Letter}\p{Number}_ -]/gu,'').replace(/ +/g,'-'));
    assert(headings.includes(decodeURIComponent(fragment)),from+' has missing anchor '+url);
  }
  links++;
}

for (const file of docs) {
  const body=read(file);
  const pattern=/(?:\b(?:href|src|srcset)="([^"]+)"|\]\(([^)]+)\)|url\("([^"]+)"\))/g;
  for (const m of body.matchAll(pattern)) validate(file,m[1]||m[2]||m[3]);
  if (!file.startsWith('README')) continue;
  const lang=file.includes('.zh-')?'zh':'en';
  const normalized=body.replaceAll('&amp;','&');
  const sample='steps-'+lang+'.html';
  assert(normalized.includes('/cuereplay/'+sample),file+' needs a working sample link');
  const guide=read('docs/'+sample).replace(/\r\n/g,'\n');
  const locale=lang==='zh'?'zh-CN':'en';
  assert(guide.includes('<html lang="'+locale+'">'),sample+' has the wrong language');
  assert.equal((guide.match(/<article\b/g)||[]).length,3,sample+' needs three steps');
  for (const tag of ['style','script']) {
    const text=guide.split('<'+tag+'>')[1].split('</'+tag+'>')[0];
    const digest=createHash('sha256').update(text).digest('base64');
    assert(guide.includes(tag+"-src 'sha256-"+digest+"'"),sample+' has stale '+tag+' policy');
  }
  for (const entry of ['frame=A','frame=B','frame=C','play=1','compare=AB&mode=diff','local=1'])
    assert(normalized.includes('?lang='+lang+'&'+entry),file+' needs '+entry);
  for (const tag of ['details','summary','p','a','picture']) {
    const open=body.match(new RegExp('<'+tag+'[ >]','g'))||[];
    const close=body.match(new RegExp('</'+tag+'>','g'))||[];
    assert.equal(open.length,close.length,file+' has unbalanced '+tag+' tags');
  }
}
for (const dir of ['docs/brand','docs/art']) {
  for (const name of fs.readdirSync(path.join(root,dir)).filter(x=>x.endsWith('.webp'))) {
    const source=JSON.parse(read(dir+'/'+name+'.json'));
    assert(source.prompt && Date.parse(source.createdAt),name+' needs provenance');
  }
}
const chinese=js.slice(js.indexOf('const zh = {'),js.indexOf('const lang = '));
const keys=new Set([...site.matchAll(/data-t="(\w+)"/g)].map(m=>m[1]));
for (const key of keys) assert(new RegExp('\\b'+key+':').test(chinese),'Missing Chinese translation for '+key);
for (const parameter of ["default-src 'none'", "connect-src 'none'", "form-action 'none'", "object-src 'none'"])
  assert(site.includes(parameter),'Missing site policy '+parameter);
assert(fs.statSync(path.join(root,'docs/brand/social.jpg')).size<1e6);
console.log('PASS v'+version+', '+links+' internal links to '+files.size+' files, '+keys.size+' translated UI labels and image sources');
