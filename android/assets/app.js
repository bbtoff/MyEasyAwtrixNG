'use strict';
// ----- outils -----
const $=i=>document.getElementById(i),pause=ms=>new Promise(r=>setTimeout(r,ms)),V1='/api/v1/';
function el(t,p,...k){const e=document.createElement(t);for(const n in p||{}){const v=p[n];if(n=='class')e.className=v;else if(n.startsWith('on'))e[n]=v;else if(n in e&&n!='list'&&!n.startsWith('aria'))e[n]=v;else e.setAttribute(n,v)}e.append(...k.filter(x=>x!=null));return e}
const b64=u=>{let s='';for(let i=0;i<u.length;i+=8192)s+=String.fromCharCode.apply(null,u.subarray(i,i+8192));return btoa(s)},octets=s=>Uint8Array.from(atob(s),c=>c.charCodeAt(0)),enc=t=>new TextEncoder().encode(t),dec=u=>new TextDecoder().decode(u);
let ditT;function dit(t,mal){const d=$('dit');d.textContent=t;d.className='vu'+(mal?' mal':'');clearTimeout(ditT);ditT=setTimeout(()=>d.className='',Math.max(mal?6000:3500,t.length*65))}
class Souci extends Error{constructor(m,c){super(m);this.code=c}}
// Chaque bouton : occupe pendant l'action, et une phrase claire si elle echoue
function fait(b,f){return async()=>{if(b&&b.dataset.occupe)return;if(b)b.dataset.occupe=1;try{await f()}catch(e){if(!(e instanceof Souci))console.error(e);dit(e instanceof Souci?e.message:'Un imprévu est arrivé. Réessaie.',true)}finally{if(b)delete b.dataset.occupe}}}
function bouton(t,f,p){const b=el('button',p||{},t);b.onclick=fait(b,f);return b}
function inter(nom,on,f){const b=el('button',{class:'sw',role:'switch','aria-checked':String(on),'aria-label':nom},el('i'));b.onclick=fait(b,async()=>{const v=b.getAttribute('aria-checked')!='true';b.setAttribute('aria-checked',String(v));try{await f(v)}catch(e){b.setAttribute('aria-checked',String(!v));throw e}});return b}
// ----- pont vers le telephone -----
const attente={};let numero=0;
function fini(id,code,corps){const a=attente[id];delete attente[id];if(a)a({code,corps})}
const WIFI="Le téléphone n'est pas en Wi-Fi. Connecte-le au Wi-Fi de la maison.";
// L'horloge a peu de memoire : une demande a la fois, et on insiste un peu si elle en manque
const files={},MUETTE=h=>h.nom+' ne répond pas. Vérifie que l\'horloge est allumée.';
function brut(h,m,c,corps,type,delai){const f=async()=>{if(h.muet&&Date.now()-h.muet<8000)throw new Souci(MUETTE(h),-1);for(let k=0;;k++)try{const x=await une(h,m,c,corps,type,delai);h.muet=0;return x}catch(e){if(e.code==-1)h.muet=Date.now();if(e.code!=507||k==4||m=='PUT'&&c.startsWith('apps/script/'))throw e;await pause(500+400*k)}},p=(files[h.host]||Promise.resolve()).then(f,f);files[h.host]=p.catch(()=>{});return p}
async function une(h,m,c,corps,type,delai){const r=await new Promise(ok=>{const id=++numero;attente[id]=ok;Pont.demande(id,h.host,m,V1+c,type||'application/json',corps==null?null:b64(corps),delai||(m=='GET'?6000:9000))});
 if(r.code>=200&&r.code<300)return octets(r.corps);if(r.code==-2)throw new Souci(WIFI,-2);if(r.code==-3)throw new Souci('Action non autorisée dans cette appli.',-3);if(r.code<0)throw new Souci(MUETTE(h),-1);
 if(r.code==401)throw new Souci('L\'horloge '+h.nom+' est protégée par un mot de passe.',401);if(r.code==507)throw new Souci('L\'horloge '+h.nom+' manque de mémoire en ce moment. Réessaie dans une minute.',507);throw new Souci('L\'horloge '+h.nom+' a refusé ('+r.code+').',r.code)}
const lit=async(h,c)=>JSON.parse(dec(await brut(h,'GET',c))),dis=(h,m,c,o)=>brut(h,m,c,o===undefined?null:enc(JSON.stringify(o)));
const script=async(h,n)=>{try{return dec(await brut(h,'GET','apps/script/'+n))}catch(e){if(e.code==404)return null;throw e}};
// L'horloge a besoin de memoire pour installer un programme : passer a l'ecran suivant et reessayer
async function installe(h,n,t){for(let k=0;;k++){try{const r=JSON.parse(dec(await brut(h,'PUT','apps/script/'+n,enc(t),'text/plain',20000)));if(r.error)throw new Souci('L\'horloge '+h.nom+' n\'a pas accepté ce changement.',0);return}catch(e){if(e.code!=507||k==5)throw e;await dis(h,'POST','apps/next');await pause(1500)}}}
async function retire(h,n){try{await dis(h,'DELETE','apps/'+n)}catch(e){if(e.code!=404)throw e}}
function icone(h,n){const f=async()=>{for(let k=0;;k++){const r=await new Promise(ok=>{const id=++numero;attente[id]=ok;Pont.demande(id,h.host,'GET','/ICONS/'+encodeURIComponent(n),'',null,15000)});if(r.code==200)return r.corps;if(r.code!=507||k==4)throw new Souci('Image illisible sur '+h.nom+'.',r.code);await pause(500+400*k)}},p=(files[h.host]||Promise.resolve()).then(f,f);files[h.host]=p.catch(()=>{});return p}
// ----- memoire du telephone -----
let M={role:null,horloges:[],code:null,phrases:null};try{Object.assign(M,JSON.parse(Pont.lit('reglages')||'{}'))}catch(e){}
const garde=()=>{if(!Pont.ecrit('reglages',JSON.stringify({...M,horloges:M.horloges.map(({uid,host,hote,nom})=>({uid,host,hote,nom}))})))throw new Souci('Le téléphone n\'a plus de place pour enregistrer.',0)};
const PHRASES=[['À table !','#FFB020','Chenille'],['Au dodo','#8F7BFF','Aucun'],['Appelle-moi','#35C8FF','Flash'],['Bravo !','#4BE36A','Arc-en-ciel'],['Je t\'aime','#FF5A9D','Cœurs'],['On part !','#FF6A3D','Vague']];
// Un enfant a ses propres messages : ceux des parents ne changent pas s'il les modifie
const PHRASES_ENFANT=[['Trop fort !','#FFB020','Arc-en-ciel'],['Gagné !','#4BE36A','Chenille'],['Salut !','#35A0FF','Vague'],['Devoirs finis','#FFFFFF','Flash'],['Câlin ?','#FF5A9D','Cœurs'],['Chut, je dors','#8F7BFF','Aucun']],mesPhrases=()=>parents()?'phrases':'phrasesEnfant',phrases=()=>M[mesPhrases()]||(parents()?PHRASES:PHRASES_ENFANT);
const COUL=[['Blanc','#FFFFFF'],['Rouge','#FF4030'],['Orange','#FFB020'],['Vert','#4BE36A'],['Bleu','#35A0FF'],['Rose','#FF5A9D']],TEINTES=['#c8231c','#b4541a','#1f6f5c','#7a3b9a','#2458a8'];
const JOLI={'amaury-rl':'Rocket League','amaury-estac':'ESTAC','amaury-f1':'Formule 1','amaury-horloge':'Formule 1','camille-galop':'Le galop','camille-saut':'Le saut d\'obstacles','camille-licorne':'La licorne','camille-pomme':'La pomme','camille-horloge':'cheval'};
const joli=n=>JOLI[n]||(n.replace(/[-_]+/g,' ').replace(/^./,c=>c.toUpperCase())),petitNom=n=>n.replace(/^awtrix[-_ ]?ng[-_ ]?/i,'')||n;
const parents=()=>M.role=='parents',TOUTES='*';let vue='animations',cible=TOUTES,occupe=0;
const miennes=()=>parents()?M.horloges:M.horloges.filter(h=>h.uid==M.role),visees=()=>{const l=miennes();return cible==TOUTES?l:l.filter(h=>h.uid==cible)};
const liste=l=>l.map(h=>h.nom).join(' et '),de=n=>/^[aeiouyhàâéèêîô]/i.test(n)?'d\''+n:'de '+n,lHorloge=l=>l.length>1?'Les horloges '+l.map(h=>de(h.nom)).join(' et ')+' redeviendront':'L\'horloge '+de(l[0].nom)+' redeviendra';
// Une action sur toutes les horloges choisies : celles qui marchent marchent, les autres sont nommees
async function partout(f,l=visees()){l.forEach(h=>h.muet=0);const r=await Promise.allSettled(l.map(f)),mal=r.map((x,i)=>[x,l[i]]).filter(x=>x[0].status=='rejected');if(mal.length){const e=mal[0][0].reason;if(!(e instanceof Souci))throw e;if(mal.length<l.length)throw new Souci(e.message+' C\'est fait pour '+liste(l.filter(h=>!mal.some(m=>m[1]==h)))+'.',e.code);throw e}}
// ----- GIF : duree et taille -----
function gif(u){let i=13,ms=0,n=0;if(u[10]&128)i+=3*(2<<(u[10]&7));const w=u[6]|u[7]<<8,h=u[8]|u[9]<<8,saute=()=>{while(i<u.length&&u[i])i+=u[i]+1;i++};while(i<u.length&&u[i]!=0x3b){if(u[i]==0x21){if(u[i+1]==0xf9){const d=(u[i+4]|u[i+5]<<8)*10;ms+=d<20?100:d}i+=2;saute()}else if(u[i]==0x2c){n++;const f=u[i+9];i+=10;if(f&128)i+=3*(2<<(f&7));i++;saute()}else break}return{w,h,ms,n}}
async function image(h,f){const k='icone-'+h.uid+'-'+f.name+'-'+f.size;h.images=h.images||{};if(h.images[k])return h.images[k];let t=Pont.lit(k);if(!t){t=await icone(h,f.name);Pont.ecrit(k,t)}return h.images[k]=t}
// ----- choix des animations : le meme programme que l'appli Windows -----
const anims=t=>{const m=/^# anims:([^\r\n]*)/m.exec(t||'');return m?m[1].split(',').map(s=>s.trim()).filter(Boolean):[]};
const valeurs=(t,n)=>{const m=new RegExp('self\\.'+n+' = \\[([^\\]]*)\\]').exec(t||'');return m?m[1].split(',').map(Number):[]};
function programme(l){const q=s=>'"'+s.replace(/\\/g,'\\\\').replace(/"/g,'\\"')+'"',j=(k,f)=>l.map(x=>f?f(x[k]):x[k]).join(', ');return `# @name     Mes animations
# @desc     Cree par MonHorloge
# anims: ${l.map(x=>x.n).join(',')}
class MesAnimations
  var names, times, xs, ys, n
  def init()
    self.names = [${j('n',q)}]
    self.times = [${j('t')}]
    self.xs = [${j('x')}]
    self.ys = [${j('y')}]
    self.n = -1
  end
  def next()
    self.n = (self.n + 1) % size(self.names)
  end
  def on_show()
    self.next()
  end
  def duration()
    if self.n < 0
      return self.times[0]
    end
    return self.times[self.n]
  end
  def on_button(btn)
    if btn == "select"
      self.next()
      return true
    end
    return false
  end
  def draw()
    clear()
    if self.n < 0
      self.n = 0
    end
    icon(self.names[self.n], self.xs[self.n], self.ys[self.n])
  end
end
return MesAnimations()
`}
function mesures(u){const g=gif(u),t=Math.floor(g.ms*1.08);return{t:Math.max(5000,Math.min(75000,t<7000&&t>0?t*Math.ceil(7000/t):t)),x:Math.max(0,32-g.w>>1),y:Math.max(0,8-g.h>>1)}}
function depart(h){const t=Pont.depart(h.hote);if(!t)return null;try{return JSON.parse(t.split('\n')[1])}catch(e){return null}}
// Tout ce qui peut passer sur une horloge : ses animations, ses ecrans d'heure, puis les ecrans fournis avec elle, meme desactives
const FOURNIS={Time:'L\'heure simple',Date:'La date',Temperature:'La température',Humidity:'L\'humidité',Battery:'La batterie'};
async function contenu(h){const apps=(await lit(h,'apps')).filter(a=>a.origin!='module'&&a.present),a=apps.find(x=>x.name=='MesAnimations'),t=a?await script(h,'MesAnimations'):null,choisies=anims(t),fichiers=(await lit(h,'files?dir=/ICONS')).files.filter(f=>/\.gif$/i.test(f.name)),ecrans=[],pris=new Set();
 for(const x of apps.filter(x=>x.origin=='script'&&!x.headless&&!x.ondemand&&/^(MaPendule|MonEcran)\d$/.test(x.name))){const s=await script(h,x.name)||'';for(const f of fichiers){const n=f.name.replace(/\.gif$/i,'');if(s.includes('"'+n+'"'))pris.add(n)}const nom=((x.meta||{}).name||x.name).replace(/^Horloge (.+)$/,(m,n)=>'L\'heure : '+(JOLI[n]||n));ecrans.push({h,app:x.name,nom,on:x.enabled})}
 for(const x of apps){const nom=x.origin=='builtin'?FOURNIS[x.name]:x.origin=='script'&&!x.headless&&!x.ondemand&&!/^(MaPendule|MonEcran)\d$|^(MesAnimations|MonMinuteur)$/.test(x.name)?(x.meta||{}).name||x.name:null;if(nom)ecrans.push({h,app:x.name,nom,on:x.enabled})}
 const l=[];for(const f of fichiers){const n=f.name.replace(/\.gif$/i,'');if(n.includes(',')||pris.has(n)&&!choisies.includes(n))continue;l.push({h,f,n,nom:joli(n),on:!!a&&a.enabled&&choisies.includes(n)})}
 const d=depart(h),ordre=d?anims(d.scripts.MesAnimations):[],rang=n=>{const i=ordre.indexOf(n);return i<0?99:i};l.sort((p,q)=>rang(p.n)-rang(q.n));
 const petites=[];for(const x of l){try{x.img=await image(h,x.f)}catch(e){if(e.code<0)throw e;petites.push(x);continue}const g=gif(octets(x.img)),i=ordre.indexOf(x.n);if(g.w<=16)petites.push(x);else{x.t=mesures(octets(x.img));if(i>=0&&d.icons[x.f.name]===x.img){const v=n=>valeurs(d.scripts.MesAnimations,n)[i];x.t={t:v('times'),x:v('xs'),y:v('ys')}}}}
 return h.contenu=[...l.filter(x=>!petites.includes(x)),...ecrans]}
async function bascule(x,on){const h=x.h,l=h.contenu;if(!on&&l.filter(y=>y.on).length==1)throw new Souci('Garde au moins une chose à afficher.',0);
 if(x.app){await dis(h,'PUT','apps/'+x.app+'/enabled',on);x.on=on;return}
 const veut=l.filter(y=>y.n&&(y==x?on:y.on));
 if(!veut.length)await dis(h,'PUT','apps/MesAnimations/enabled',false);
 else{const apps=await lit(h,'apps'),a=apps.find(y=>y.name=='MesAnimations'),vieux=a?await script(h,'MesAnimations'):null,noms=anims(vieux),t=valeurs(vieux,'times'),xs=valeurs(vieux,'xs'),ys=valeurs(vieux,'ys');
  await installe(h,'MesAnimations',programme(veut.map(y=>{const i=noms.indexOf(y.n);return i>=0&&t[i]>0?{n:y.n,t:t[i],x:xs[i]||0,y:ys[i]||0}:{n:y.n,...y.t}})));if(a&&!a.enabled)await dis(h,'PUT','apps/MesAnimations/enabled',true)}
 x.on=on}
async function montre(x){if(x.app){if(!x.on)throw new Souci('Active-la d\'abord.',0);await dis(x.h,'PUT','apps/active',{name:x.app})}else await dis(x.h,'POST','notifications',{name:'mea',icon:x.n,text:'',durationMs:Math.min(30000,x.t.t),stack:false,wakeup:true})}
// ----- messages -----
function effet(n,c){const u=octets(EFFETS[n]);if(['Flash','Chenille','Vague'].includes(n)){const v=parseInt(c.slice(1),16);u[16]=v>>16;u[17]=v>>8&255;u[18]=v&255}return'data:image/gif;base64,'+b64(u)}
async function envoie(texte,c,fx,son,reste){await partout(async h=>{const s=son?{sound:{rtttl:'doux:d=4,o=5,b=120:g,c6'}}:{};
 if(EFFETS[fx])await dis(h,'POST','notifications',{name:'mea-effet',icon:effet(fx,c),text:'',durationMs:2500,stack:false,wakeup:true,...s});
 if(texte)await dis(h,'POST','notifications',{name:'mea',text:texte,textColor:c,durationMs:10000,repeat:1,wakeup:true,stack:!!EFFETS[fx],scroll:{speed:100,direction:'left',mode:'wrap',whenFits:'static',entry:'inline',holdMs:1000},...(reste?{hold:true}:{}),...(EFFETS[fx]?{}:s)})})}
// ----- nuit douce : regles ecrites comme dans l'appli Windows -----
const regles=t=>{const m=/^# regles: ([A-Za-z0-9+/=]*)/m.exec(t||'');if(!m)return[];return dec(octets(m[1])).split('\n').filter(Boolean).map(l=>l.split('\t'))},brutLum=r=>{const p=r[8].split(';');return[Math.max(2,Math.round(Math.max(1,Math.min(100,+p[0]||4))*2.55)),Math.max(0,Math.min(60,p[1]===undefined||isNaN(+p[1])?15:+p[1]))]};
const heure=m=>{m=+m;return(m/60|0)+' h'+(m%60?' '+String(m%60).padStart(2,'0'):'')};
function programmeNuit(vieux,l){const base=vieux&&/self\.dims = /.test(vieux)?vieux:NUIT,ligne=n=>{const m=new RegExp('^    self\\.'+n+' = \\[.*\\]$','m').exec(vieux||'');return m?m[0]:'    self.'+n+' = []'},d=l.filter(r=>r[0]=='lum'&&r[1]=='1').map(r=>`[${r[2]}, ${r[3]}, "${r[4]}", ${brutLum(r).join(', ')}]`).join(', ');
 return base.replace(/^# regles: .*$/m,()=>'# regles: '+b64(enc(l.map(r=>r.join('\t')).join('\n')))).replace(/^    self\.nights = \[.*\]$/m,()=>ligne('nights')).replace(/^    self\.msgs = \[.*\]$/m,()=>ligne('msgs')).replace(/^    self\.dims = \[.*\]$/m,()=>'    self.dims = ['+d+']')}
let NUIT='';try{NUIT=JSON.parse(Pont.depart('AwtrixNG-Amaury').split('\n')[1]).scripts.MaProgrammation}catch(e){}
async function nuit(h,on){const t=await script(h,'MaProgrammation');if(t&&!/^# regles: /m.test(t))throw new Souci('La programmation de '+h.nom+' vient d\'une autre appli.',0);const l=regles(t),n=l.filter(r=>r[0]=='lum');if(n.length)n.forEach(r=>r[1]=on?'1':'0');else if(on)l.push(['lum','1','1260','420','1111111','#FFD200','','0','4;15']);else return;await installe(h,'MaProgrammation',programmeNuit(t,l))}
async function jour(h){try{const o=await lit(h,'apps/MaProgrammation/data'),v=o.jour;return Array.isArray(v)&&v.length>1&&typeof v[0]=='boolean'?{autoBrightness:v[0],brightness:v[1]}:null}catch(e){if(e.code==404||e.code==503)return null;throw e}}
// ----- minuteur : un petit programme sur l'horloge, qui continue sans le telephone -----
// « fin » compte depuis l'allumage de l'horloge : apres une coupure il ne repart pas
const minuteur=(fin,ms)=>`# @name     Minuteur
# @desc     Cree par MyEasyAwtrixNG
class MonMinuteur
  var fin, s, x
  def init()
    self.fin = ${fin}
    self.s = ""
    self.x = 16
    if self.fin - now_ms() > ${ms+5000}
      self.fin = nil
    end
    self.loop()
  end
  def should_show()
    return self.fin != nil
  end
  def duration()
    if self.fin == nil
      return 1000
    end
    return max(1000, self.fin - now_ms() + 1500)
  end
  def loop()
    if self.fin == nil
      return
    end
    var r = (self.fin - now_ms() + 999) / 1000
    if r <= 0
      self.fin = nil
      self.s = ""
      notify({"text": "FINI !", "textColor": 0xFFB020, "textBlinkMs": 700, "durationMs": 15000, "wakeup": true, "sound": {"rtttl": "fini:d=8,o=6,b=140:c,e,g,e,c,e,g"}})
      rotation.next()
      return
    end
    self.s = format("%d:%02d", r / 60, r % 60)
    self.x = (width() - text_width(self.s)) / 2
  end
  def draw()
    clear()
    text(self.x, 6, self.s, 0xFFB020)
  end
end
return MonMinuteur()
`;
async function lance(h,min){const d=await lit(h,'device'),ms=min*60000;await installe(h,'MonMinuteur',minuteur(Math.round(d.uptimeSeconds*1000)+ms+1500,ms+1500));const a=(await lit(h,'apps')).find(x=>x.name=='MonMinuteur');if(a&&!a.enabled)await dis(h,'PUT','apps/MonMinuteur/enabled',true);await pause(1000);for(let k=0;;k++)try{await dis(h,'PUT','apps/active',{name:'MonMinuteur'});break}catch(e){if(k==3||e.code<0)throw e;await pause(1000)}}
// ----- lire tout l'affichage, et le remettre : memes regles que l'appli Windows -----
const CLES=['brightness','autoBrightness','appDurationMs','autoTransition','transitionEffect','textColor','timeColor','dateColor','temperatureColor','humidityColor','batteryColor','timeMode','timeShowSeconds','time24h','dateShowWeekday'],NOTRE=/^(MesAnimations|MaProgrammation|MesResultats|MaPendule[1-3]|MonEcran[1-6])$/,egal=(a,b)=>JSON.stringify(a)===JSON.stringify(b);
async function etat(h){const s=await lit(h,'settings'),settings={};for(const k of CLES)if(k in s)settings[k]=s[k];const all=(await lit(h,'apps')).filter(a=>a.origin!='module'&&a.present),scripts={},configs={};
 for(const a of all.filter(a=>a.origin=='script')){if(NOTRE.test(a.name))scripts[a.name]=await script(h,a.name);else if(a.config&&!configs[a.name]){const v={};for(const f of (await lit(h,'apps/'+a.name+'/config')).fields)if(f.value!=null)v[f.key]=f.value;configs[a.name]=v}}
 const j=scripts.MaProgrammation?await jour(h):null;Object.assign(settings,j||{});const icons={},skipped=[];
 for(const f of (await lit(h,'files?dir=/ICONS')).files)try{icons[f.name]=await image(h,f)}catch(e){if(e.code<0)throw e;skipped.push(f.name)}
 return{settings,apps:all.map(a=>[a.name,a.enabled]),configs,scripts,icons,skipped,dim:!!j}}
const saut=(v,n)=>new Set([...(v.skipped||[]),...(n.skipped||[])]);
const difR=(v,n)=>{const o={};for(const k in v.settings){const a=v.settings[k];if(n.dim&&/rightness$/.test(k)||!(k in n.settings)||egal(a,n.settings[k])||a==null&&!k.endsWith('Color')||k=='brightness'&&v.settings.autoBrightness)continue;o[k]=a}return o};
const difC=(v,n,a)=>{const o={},m=n.configs[a]||{};for(const k in v.configs[a])if(k in m&&!egal(v.configs[a][k],m[k]))o[k]=v.configs[a][k];return o};
function ordre(v,apps){const la=new Set(apps.map(a=>a[0])),on=v.apps.filter(a=>a[1]&&la.has(a[0])).map(a=>a[0]),off=v.apps.filter(a=>!a[1]&&la.has(a[0])).map(a=>a[0]),connu=new Set([...on,...off]);for(const a of apps)if(!connu.has(a[0]))(a[1]?on:off).push(a[0]);return[on,[...new Set(off)]]}
const bonOrdre=(v,apps)=>{const o=ordre(v,apps);return egal(o[0],apps.filter(a=>a[1]).map(a=>a[0]))&&egal([...o[1]].sort(),[...new Set(apps.filter(a=>!a[1]).map(a=>a[0]))].sort())};
function ecarts(v,n){const l=[],s=saut(v,n),u=(a,b)=>[...new Set([...Object.keys(a),...Object.keys(b)])];if(u(v.icons,n.icons).some(k=>!s.has(k)&&v.icons[k]!==n.icons[k]))l.push('images');if(u(v.scripts,n.scripts).some(k=>v.scripts[k]!==n.scripts[k]))l.push('écrans');if(Object.keys(v.configs).some(a=>Object.keys(difC(v,n,a)).length))l.push('réglages d\'un écran');if(!bonOrdre(v,n.apps))l.push('ordre des écrans');if(Object.keys(difR(v,n)).length)l.push('apparence');return l}
const poids=t=>t.length*3/4-(t.endsWith('==')?2:t.endsWith('=')?1:0);
async function envoieImage(h,n,t){const b='----MyEasyAwtrixNG7d93b1',a=enc('--'+b+'\r\nContent-Disposition: form-data; name="file"; filename="'+n+'"\r\nContent-Type: image/'+(/\.gif$/i.test(n)?'gif':'jpeg')+'\r\n\r\n'),d=octets(t),z=enc('\r\n--'+b+'--\r\n'),u=new Uint8Array(a.length+d.length+z.length);u.set(a);u.set(d,a.length);u.set(z,a.length+d.length);await brut(h,'POST','files?dir=/ICONS',u,'multipart/form-data; boundary='+b,60000)}
const sombre=t=>{const d=new Date,m=d.getHours()*60+d.getMinutes(),w=d.getDay();return regles(t).some(r=>r[0]=='nuit'&&r[1]=='1'&&(+r[2]<+r[3]?r[4][w]=='1'&&m>=+r[2]&&m<+r[3]:r[4][w]=='1'&&m>=+r[2]||r[4][(w+6)%7]=='1'&&m<+r[3]))};
async function remet(h,v,n,dire){const s=saut(v,n),env=Object.keys(v.icons).filter(k=>!s.has(k)&&v.icons[k]!==n.icons[k]),ote=Object.keys(n.icons).filter(k=>!s.has(k)&&(!(k in v.icons)||env.includes(k))),fs=await lit(h,'files?dir=/ICONS');
 if(env.reduce((a,k)=>a+poids(v.icons[k]),0)>fs.totalBytes-fs.usedBytes-8192+ote.reduce((a,k)=>a+poids(n.icons[k]),0))throw new Souci('Plus assez de place dans l\'horloge '+h.nom+'. Rien n\'a été changé.',0);
 for(const k of ote)await brut(h,'DELETE','files?path=/ICONS/'+encodeURIComponent(k));let i=0;for(const k of env){dire('Je remets les images ('+ ++i+' sur '+env.length+')…');await envoieImage(h,k,v.icons[k])}
 dire('Je remets les écrans…');let att=false;for(const k in n.scripts)if(!(k in v.scripts)){await retire(h,k);att=true}for(const k in v.scripts)if(v.scripts[k]!==n.scripts[k]){await installe(h,k,v.scripts[k]);att=true}
 for(const a in v.configs){const d=difC(v,n,a);if(Object.keys(d).length){await dis(h,'PATCH','apps/'+a+'/config',d);att=true}}if(att)await pause(1000);
 const apps=(await lit(h,'apps')).filter(a=>a.origin!='module').map(a=>[a.name,a.enabled]);if(!bonOrdre(v,apps)){const o=ordre(v,apps);await dis(h,'PUT','apps/order',{order:o[0],disabled:o[1]})}
 const r=difR(v,n);if(Object.keys(r).length)await dis(h,'PATCH','settings',r);if(n.dim&&!regles(v.scripts.MaProgrammation).some(x=>x[0]=='lum'))await dis(h,'PATCH','settings',{autoBrightness:v.settings.autoBrightness,brightness:v.settings.brightness});
 if(sombre(n.scripts.MaProgrammation)&&!sombre(v.scripts.MaProgrammation))await dis(h,'PATCH','display',{power:true})}
async function revient(h,v,copie,dire){dire('Je regarde l\'horloge '+h.nom+'…');await retire(h,'MonMinuteur');const n=await etat(h);if(!ecarts(v,n).length)return false;
 // sans copie de l'etat actuel, on ne touche a rien
 if(copie&&!Pont.ecrit('avant-'+h.uid,JSON.stringify({date:Date.now(),etat:n})))throw new Souci('Le téléphone n\'a plus de place pour une copie. Rien n\'a été changé.',0);
 await remet(h,v,n,dire);const r=ecarts(v,await etat(h));if(r.length)throw new Souci('Presque tout est revenu sur '+h.nom+', sauf : '+r.join(', ')+'. Tu peux recommencer.',0);return true}
// ----- direct -----
let ecranOK=true,tour=0;function visible(v){const a=ecranOK;ecranOK=v;if(v)majAuto();if(v&&!a&&M.role){direct();if($('voile').hidden)page()}}
function peins(c,p){const x=c.getContext('2d'),d=x.createImageData(c.width,c.height);for(let i=0;i<p.length;i++){const v=p[i];
  // l'horloge envoie de la lumiere : relever les tons sombres pour un ecran de telephone
  d.data.set([(v>>16&255),(v>>8&255),(v&255)].map(k=>Math.round(255*Math.pow(k/255,.75))).concat(255),i*4)}x.putImageData(d,0,0)}
// Une horloge muette est signalee sur son ecran ; on la cherche une fois, puis on attend son retour
async function direct(){const moi=++tour;await Promise.all(visees().map(async h=>{let rate=0;while(moi==tour&&ecranOK){const c=$('ecran-'+h.uid);if(!c)return;try{const s=await lit(h,'display/screen');if(moi!=tour)return;if(c.width!=s.width||c.height!=s.height){c.width=s.width;c.height=s.height}peins(c,s.pixels);rate=0;h.cherchee=false;if(h.absente){h.absente=false;c.parentElement.classList.remove('absente');if(vue!='message'&&!occupe&&$('voile').hidden){page();return}}}catch(e){if(moi!=tour)return;if(++rate>1&&e.code==-1){h.absente=true;c.parentElement.classList.add('absente');if(!h.cherchee&&!occupe){h.cherchee=true;retrouve(h)}}}await pause(rate?Math.min(5000,1500*rate):250)}}))}
// ----- recherche -----
let suivi=null;function avance(f,t){if(suivi)suivi(f/t)}
async function cherche(){const r=await new Promise(ok=>{const id=++numero;attente[id]=ok;Pont.cherche(id)});if(r.code==-2)throw new Souci(WIFI,-2);const o=JSON.parse(dec(octets(r.corps))||'{}');return Object.keys(o).map(k=>{let d={};try{d=JSON.parse(o[k])}catch(e){}return{host:k,uid:String(d.uid||k),hote:d.hostname||k,nom:petitNom(d.hostname||k)}}).sort((a,b)=>a.nom.localeCompare(b.nom))}
let enQuete=false;async function retrouve(seule){if(enQuete)return;enQuete=true;const auto=seule&&seule.uid;if(!auto)dit('Je recherche l\'horloge…');try{const l=await cherche();let n=0,change=false;for(const h of M.horloges){const t=l.find(x=>x.uid==h.uid);if(t){n++;if(t.host!=h.host)change=true;h.host=t.host;h.hote=t.hote;h.nom=t.nom;h.muet=0}}const manque=M.horloges.filter(h=>!l.some(x=>x.uid==h.uid));if(change)garde();
 if(auto){if(change&&!occupe&&$('voile').hidden){dit('Horloge retrouvée.');page()}}else if(!manque.length){dit(M.horloges.length>1?'Horloges retrouvées.':'Horloge retrouvée.');page()}else{dit(liste(manque)+(manque.length>1?' : introuvables':' : introuvable')+'. Vérifie que l\'horloge est allumée, et que ce téléphone est sur le même Wi-Fi.',true);if(n)page()}}catch(e){if(!auto)dit(e.message,true)}finally{enQuete=false}}
// ----- mise a jour de l'appli : signalee seulement, l'appli n'installe rien -----
const plusRecent=(a,b)=>{const x=a.split('.').map(Number),y=b.split('.').map(Number);for(let i=0;i<3;i++)if((x[i]||0)!=(y[i]||0))return(x[i]||0)>(y[i]||0);return false};
const appelle=f=>new Promise(ok=>{const id=++numero;attente[id]=ok;f(id)});
let maj=null,majTexte='',majVu=0;
// Le numero vient du nom de l'APK : une version publiee pour Windows seulement n'est pas proposee
async function majCherche(){const r=await appelle(id=>Pont.majFiche(id));let o=null;if(r.code==200)try{o=JSON.parse(dec(octets(r.corps)))}catch(e){}if(!o)throw new Souci('Impossible de vérifier. Regarde la connexion internet.',-1);majVu=Date.now();
 for(const a of o.assets||[]){const n=/^MyEasyAwtrixNG-(\d+(?:\.\d+){1,2})\.apk$/.exec(a.name||'');if(n&&plusRecent(n[1],Pont.version()))return{v:n[1]}}return null}
async function majAuto(){if(Date.now()-majVu<21600000)return;try{const m=await majCherche();if(m){maj=m;majTexte='';montreMaj()}}catch(e){}}
function montreMaj(){const d=$('maj');d.hidden=!maj;if(!maj)return;d.replaceChildren(el('div',{role:'status'},majTexte||'La version '+maj.v+' de l\'appli est disponible.'));d.append(el('div',{class:'rang'},el('button',{class:'on',onclick:majPage},'Voir la page'),el('button',{onclick(){maj=null;montreMaj()}},'Plus tard')))}
function majPage(){majTexte='Sur la page, télécharge MyEasyAwtrixNG-'+maj.v+'.apk puis ouvre-le. Tes réglages sont gardés.';montreMaj();Pont.majPage()}
function majSansPage(){majTexte='Aucun navigateur sur ce téléphone. Va sur github.com/bbtoff/MyEasyAwtrixNG.';if(maj)montreMaj()}
const carteMaj=()=>[el('h2',{},'L\'appli'),el('div',{class:'carte'},el('span',{class:'nom'},'MyEasyAwtrixNG',el('small',{},'Version '+Pont.version())),bouton('Mise à jour ?',async()=>{maj=await majCherche();majTexte='';montreMaj();dit(maj?'La version '+maj.v+' est disponible, en haut de l\'écran.':'Tu as la dernière version.')}))];
// ----- boites -----
let ferme=null;function boite(k,fin){$('boite').replaceChildren(...k);$('voile').hidden=false;ferme=()=>{$('voile').hidden=true;ferme=null;if(fin)fin()}}
const demande=(titre,t,oui)=>new Promise(ok=>{let v=false;boite([el('h1',{},titre),el('p',{},t),el('button',{class:'go',onclick(){v=true;ferme()}},oui),el('button',{onclick(){ferme()}},'Ne rien faire')],()=>ok(v))});
function saisieCode(titre,t,ok){const i=el('input',{type:'tel',class:'code',maxLength:4,inputMode:'numeric',autocomplete:'off','aria-label':'Code à 4 chiffres'});i.style.webkitTextSecurity='disc';i.oninput=()=>{i.value=i.value.replace(/\D/g,'');if(i.value.length==4){const v=i.value;i.value='';ok(v)}};boite([el('h1',{},titre),el('p',{},t),i,el('button',{onclick(){ferme()}},'Retour')]);i.focus()}
let essais=0,bloque=0;function avecCode(suite){if(!M.code)return suite();saisieCode('Code des parents','Pour changer d\'utilisateur, tape le code à 4 chiffres.',v=>{if(Date.now()<bloque)return dit('Trop d\'essais. Attends une minute.',true);if(v==M.code){essais=0;$('dit').className='';ferme();suite()}else{if(++essais>=5){essais=0;bloque=Date.now()+60000}dit('Ce n\'est pas le bon code.',true)}})}
function retour(){if(ferme){ferme();return true}if(M.role&&vue!='animations'){vue='animations';page();return true}return false}
// ----- premiere ouverture -----
function plein(titre,...k){tour++;$('titre').textContent=titre;$('qui').hidden=true;$('choix').hidden=true;$('leds').replaceChildren();$('nav').hidden=true;$('page').replaceChildren(...k.filter(Boolean))}
async function accueil(){const b=el('i');suivi=v=>b.style.width=Math.round(v*100)+'%';plein('Bonjour !',el('p',{},'Je cherche les horloges de la maison…'),el('div',{class:'barre'},b));let l=[],mal='';try{l=await cherche()}catch(e){mal=e.message}suivi=null;
 if(!l.length)return plein('Aucune horloge trouvée',el('p',{},mal||'Vérifie que l\'horloge est allumée, et que ce téléphone est sur le même Wi-Fi qu\'elle.'),mal?null:el('p',{},'Si l\'horloge affiche AP MODE, elle ne connaît pas encore ce Wi-Fi : suis la fiche Wi-Fi.'),bouton('Chercher à nouveau',accueil,{class:'go'}),M.role?bouton('Retour',()=>page()):null);
 plein('Qui utilise ce téléphone ?',el('p',{},'Les parents ont toutes les horloges. Un enfant a seulement la sienne.'),bouton('Parents',()=>choisit(l),{class:'go'}),...l.map(h=>bouton(h.nom,()=>code(()=>entre(h.uid,[h])))),M.role?bouton('Retour',()=>page()):null)}
function choisit(l){const connus=new Set(M.horloges.map(h=>h.uid)),livre=l.filter(h=>Pont.depart(h.hote)),pris=new Set(l.filter(h=>parents()&&connus.size?connus.has(h.uid):livre.length?livre.includes(h):true).map(h=>h.uid));
 plein('Quelles horloges ?',el('p',{},'Seules les horloges activées recevront tes messages.'),...l.map(h=>el('div',{class:'carte'},el('span',{class:'nom'},h.nom,el('small',{},h.host)),inter(h.nom,pris.has(h.uid),v=>{v?pris.add(h.uid):pris.delete(h.uid)}))),bouton('Continuer',()=>{if(!pris.size)throw new Souci('Choisis au moins une horloge.',0);code(()=>entre('parents',l.filter(h=>pris.has(h.uid))))},{class:'go'}))}
function code(suite){if(M.code)return suite();saisieCode('Crée le code des parents','4 chiffres, à garder pour toi. Il sera demandé pour quitter l\'accès d\'un enfant.',v=>{saisieCode('Encore une fois','Tape le même code.',w=>{if(v!=w){dit('Les deux codes sont différents.',true);return code(suite)}M.code=v;garde();$('dit').className='';ferme();suite()})})}
function entre(role,l){M.role=role;M.horloges=l.map(h=>({uid:h.uid,host:h.host,hote:h.hote,nom:h.nom}));garde();cible=l.length>1?TOUTES:l[0].uid;vue='animations';page()}
// ----- ecrans -----
const VUES={animations:'Animations',message:'Message',soir:'Le soir'};let nPage=0;
function page(){const l=miennes();if(!l.length)return accueil();if(l.length==1)cible=l[0].uid;else if(cible!=TOUTES&&!l.some(h=>h.uid==cible))cible=TOUTES;const moi=++nPage,i=M.horloges.findIndex(h=>h.uid==cible),connu={Amaury:TEINTES[0],Camille:TEINTES[1]};
 document.documentElement.style.setProperty('--a',cible==TOUTES?'#4a3fb0':connu[M.horloges[i].nom]||TEINTES[2+i%3]);$('titre').textContent=parents()?vue=='message'?'Envoyer un message':vue=='soir'?'Le soir et le reste':'Mes horloges':vue=='message'?'Mon message':vue=='soir'?'Mes réglages':'Mon horloge';
 $('qui').hidden=false;$('qui').textContent=parents()?'Parents':l[0].nom;$('qui').setAttribute('aria-label','Changer d\'utilisateur');$('qui').onclick=()=>parents()?accueil():avecCode(accueil);
 $('choix').hidden=l.length<2;$('choix').replaceChildren(...(l.length<2?[]:[{uid:TOUTES,nom:l.length==2?'Les deux':'Toutes'},...l]).map(h=>el('button',{class:h.uid==cible?'on':'','aria-pressed':String(h.uid==cible),onclick(){cible=h.uid;page()}},h.nom)));
 $('leds').replaceChildren(...visees().map(h=>el('div',{class:'led'+(h.absente?' absente':'')},el('span',{class:'dort'},h.nom+' ne répond pas'),el('canvas',{id:'ecran-'+h.uid,width:32,height:8,role:'img','aria-label':'Ce que montre l\'horloge '+h.nom}))));
 $('nav').hidden=false;$('nav').replaceChildren(...Object.keys(VUES).map(v=>{const b=el('button',{onclick(){vue=v;page()}},!parents()&&v=='soir'?'Réglages':VUES[v]);if(v==vue)b.setAttribute('aria-current','page');return b}));
 direct();({animations:pAnimations,message:pMessage,soir:pSoir})[vue](moi)}
async function charge(moi,f){const p=$('page');p.replaceChildren(el('p',{},'Un instant…'));try{const k=await f();if(moi==nPage)p.replaceChildren(...k.filter(Boolean))}catch(e){if(!(e instanceof Souci))console.error(e);if(moi==nPage)p.replaceChildren(el('p',{},e instanceof Souci?e.message:'Un imprévu est arrivé.'),bouton('Réessayer',()=>page(),{class:'go'}),bouton('Chercher l\'horloge',retrouve))}}
function absente(h,e){if(!(e instanceof Souci))console.error(e);const b=bouton('Réessayer',()=>{h.muet=0;page()});return el('div',{class:'carte'},el('span',{class:'nom'},e instanceof Souci?e.message:'Un imprévu est arrivé avec '+h.nom+'.'),b)}
// Une partie par horloge : si l'une ne repond pas, l'autre s'affiche quand meme
let eteintes=false,compte=()=>{};
function pAnimations(moi){const v=visees(),deux=v.length>1,listes=new Map(),blocs=v.map(h=>{const d=el('div',{class:'bloc'},el('p',{},deux?h.nom+' : un instant…':'Un instant…'));contenu(h).then(l=>{if(moi==nPage){listes.set(h,l);remplit(h,d)}},e=>{if(moi==nPage)d.replaceChildren(absente(h,e))});return d}),tout=el('button',{onclick(){filtre(false)}},'Tout'),off=el('button',{onclick(){filtre(true)}}),
 remplit=(h,d)=>{const l=listes.get(h).filter(x=>!eteintes||!x.on);d.replaceChildren(...l.length?l.map(x=>carteAnim(x,deux)):[el('p',{},deux?h.nom+' : rien n\'est désactivé.':'Rien n\'est désactivé.')]);compte()},
 filtre=f=>{eteintes=f;v.forEach((h,i)=>{if(listes.has(h))remplit(h,blocs[i])});compte();$('page').scrollTop=0};
 compte=()=>{const n=[...listes.values()].flat().filter(x=>!x.on).length;off.textContent='Désactivées'+(listes.size?' ('+n+')':'');for(const[b,f]of[[tout,false],[off,true]]){b.className=eteintes==f?'on':'';b.setAttribute('aria-pressed',String(eteintes==f))}};
 compte();$('page').replaceChildren(el('h2',{},'Ce qui passe sur l\'horloge'),el('div',{class:'rang'},tout,off),...blocs)}
function carteAnim(x,deux){const nom=x.nom+(x.app&&deux?' ('+x.h.nom+')':''),texte=v=>v?'Voir maintenant':x.app?'Désactivée':'Désactivée, voir quand même',petit=el('small',{},texte(x.on)),c=el('div',{class:'carte'+(x.on?'':' eteint')},x.img?el('div',{class:'led'},el('img',{src:'data:image/gif;base64,'+x.img,alt:''})):null,bouton(nom,async()=>{await montre(x);dit(nom+' passe maintenant.')},{class:'nom'}),inter(nom,x.on,async v=>{occupe++;try{await bascule(x,v)}finally{occupe--}c.className='carte'+(v?'':' eteint');petit.textContent=texte(v);compte();dit(nom+(v?' est de retour.':' ne passera plus.'))}));c.querySelector('.nom').append(petit);return c}
let brouillon={t:'',c:'#FFFFFF',fx:'Flash',son:true,reste:false};
function choixCouleur(c,f){const r=el('div',{class:'coul'});r.append(...COUL.map(x=>{const b=el('button',{'aria-label':x[0],'aria-pressed':String(x[1]==c),onclick(){for(const y of r.children)y.setAttribute('aria-pressed',String(y==b));f(x[1])}});b.style.background=x[1];if(x[1]=='#FFFFFF')b.style.borderColor='#b6bdcc';return b}));return r}
function choixEffet(n,f){const r=el('div',{class:'grille trois'});r.append(...['Aucun',...Object.keys(EFFETS)].map(k=>{const b=bouton(k,async()=>{for(const y of r.children){y.className=y==b?'on':'';y.setAttribute('aria-pressed',String(y==b))}await f(k)},{class:k==n?'on':'','aria-pressed':String(k==n)});return b}));return r}
function pMessage(){const B=brouillon,t=el('input',{type:'text',maxLength:100,placeholder:'Bonne chance pour demain !',value:B.t,'aria-label':'Ton message',oninput(){B.t=t.value}}),ouvre=async(x)=>{await envoie(x[0],x[1],x[2],B.son,B.reste);dit('Affiché '+(parents()?'chez '+liste(visees()):'sur ton horloge')+' : « '+x[0]+' »')};
 const go=bouton('Envoyer',async()=>{const s=t.value.trim();if(!s){t.focus();throw new Souci('Écris d\'abord un message.',0)}t.blur();await ouvre([s,B.c,B.fx])},{class:'go'});t.onkeydown=e=>{if(e.key=='Enter')go.click()};
 $('page').replaceChildren(el('div',{class:'rang'},el('h2',{style:'flex:1;align-self:center'},'En un geste'),el('button',{class:'lien',style:'flex:none',onclick:pPhrases},'Modifier')),el('div',{class:'grille'},...phrases().map(x=>bouton(x[0],()=>ouvre(x)))),el('h2',{},'Ou ton message'),t,choixCouleur(B.c,c=>B.c=c),el('h2',{},'Pour attirer l\'œil'),choixEffet(B.fx,async k=>{B.fx=k}),
 bouton('Essayer l\'effet sur l\'horloge',async()=>{if(!EFFETS[B.fx])throw new Souci('Choisis d\'abord un effet.',0);await envoie('',B.c,B.fx,false,false);dit('Effet « '+B.fx+' » envoyé.')}),
 el('div',{class:'carte'},el('span',{class:'nom'},'Faire un petit son'),inter('Faire un petit son',B.son,v=>{B.son=v})),el('div',{class:'carte'},el('span',{class:'nom'},'Rester affiché',el('small',{},'jusqu\'à l\'appui sur l\'horloge')),inter('Rester affiché',B.reste,v=>{B.reste=v})),go,bouton('Retirer le message affiché',async()=>{await partout(h=>dis(h,'DELETE','notifications/active'));dit('Message retiré.')}))}
function pPhrases(){const l=phrases();boite([el('h1',{},'Mes messages tout prêts'),...l.map((x,i)=>el('button',{onclick(){phrase(i)}},x[0])),l.length<12?el('button',{class:'lien',onclick(){phrase(-1)}},'+ Ajouter un message'):null,el('button',{class:'go',onclick(){ferme()}},'Terminé')].filter(Boolean),()=>{if(vue=='message')page()})}
function phrase(i){const x=i<0?['','#FFFFFF','Aucun']:[...phrases()[i]],t=el('input',{type:'text',maxLength:100,value:x[0],'aria-label':'Texte du message'}),change=f=>{const l=phrases().map(p=>[...p]);f(l);M[mesPhrases()]=l;garde();pPhrases()};boite([el('h1',{},i<0?'Nouveau message':'Modifier'),t,choixCouleur(x[1],c=>x[1]=c),el('h2',{},'Pour attirer l\'œil'),choixEffet(x[2],k=>{x[2]=k}),bouton('Enregistrer',()=>{x[0]=t.value.trim();if(!x[0])throw new Souci('Écris d\'abord un message.',0);change(l=>i<0?l.push(x):l[i]=x)},{class:'go'}),i>=0&&phrases().length>1?bouton('Supprimer ce message',()=>change(l=>l.splice(i,1))):null,el('button',{onclick:pPhrases},'Retour')].filter(Boolean))}
function pSoir(moi){return charge(moi,async()=>{const v=visees(),R=await Promise.allSettled(v.map(async h=>({h,s:await lit(h,'settings'),d:await lit(h,'display'),t:await script(h,'MaProgrammation'),j:await jour(h)}))),I=R.filter(x=>x.status=='fulfilled').map(x=>x.value);if(!I.length)throw R[0].reason;const l=I.map(x=>x.h),tous=f=>partout(f,l),pannes=R.map((x,i)=>x.status=='rejected'?absente(v[i],x.reason):null),un=I[0],auto=I.every(x=>x.s.autoBrightness),baisse=I.some(x=>x.j),lum=regles(un.t).find(r=>r[0]=='lum')||['','0','1260','420'];
 const pc=v=>Math.max(1,Math.round(v/2.55))+' %',val=el('span',{},auto?'automatique':pc(un.s.brightness)),r=el('input',{type:'range',min:3,max:255,value:un.s.brightness,'aria-label':'Luminosité'});let sa;
 r.oninput=()=>{val.textContent=pc(r.value)};r.onchange=fait(null,async()=>{await tous(h=>dis(h,'PATCH','settings',{autoBrightness:false,brightness:+r.value}));sa.setAttribute('aria-checked','false');dit(baisse?'C\'est réglé jusqu\'au matin.':'Luminosité réglée.')});
 sa=inter('S\'adapter à la lumière de la pièce',auto,async v=>{await tous(h=>dis(h,'PATCH','settings',{autoBrightness:v}));val.textContent=v?'automatique':pc(r.value);dit(v?'La luminosité s\'adapte toute seule.':'Règle la luminosité avec le curseur.')});
 const carte=(n,p,s)=>el('div',{class:'carte'},el('span',{class:'nom'},n,p?el('small',{},p):null),s),dep=l.filter(h=>depart(h)),avant=l.filter(h=>Pont.lit('avant-'+h.uid));
 const grand=(titre,quoi,f)=>async()=>{occupe++;let n=0;const p=el('p',{},'…');boite([el('h1',{},titre),p,el('p',{},'Laisse l\'appli ouverte.')]);const f0=ferme;ferme=()=>{};try{for(const h of quoi)if(await f(h,t=>p.textContent=t))n++}finally{occupe--;ferme=f0;ferme()}page();return n};
 return[...pannes,el('h2',{},'Luminosité : ',val),r,baisse?el('p',{},el('small',{},'La nuit douce est en cours : ce réglage vaut jusqu\'au matin.')):null,carte('S\'adapter à la lumière','de la pièce',sa),
 parents()?carte('Nuit douce','lumière basse de '+heure(lum[2])+' à '+heure(lum[3]),inter('Nuit douce',I.every(x=>regles(x.t).some(q=>q[0]=='lum'&&q[1]=='1')),async v=>{await tous(h=>nuit(h,v));dit(v?'Nuit douce activée.':'Nuit douce désactivée.')})):null,
 parents()?carte('Affichage','l\'horloge marche toujours quand il est coupé',inter('Affichage',I.some(x=>x.d.power),async v=>{await tous(h=>dis(h,'PATCH','display',{power:v}));dit(v?'Affichage rallumé.':'Affichage coupé, l\'horloge reste allumée. Pour le rallumer : ici, ou deux appuis rapides sur son bouton du milieu.')})):null,
 el('h2',{},'Minuteur sur l\'horloge'),el('div',{class:'grille'},...[5,10,20,30].map(m=>bouton(m+' min',async()=>{await tous(h=>lance(h,m));dit('Minuteur de '+m+' min lancé chez '+liste(l)+'.')}))),bouton('Arrêter le minuteur',async()=>{await tous(h=>retire(h,'MonMinuteur'));dit('Minuteur arrêté.')}),
 dep.length||avant.length?el('h2',{},'En cas de bêtise'):null,
 dep.length?bouton('Remettre comme au départ',async()=>{if(!await demande('Remettre comme au départ ?',lHorloge(dep)+' comme le jour du cadeau. Ce qui a été ajouté depuis sera retiré, mais tu pourras revenir en arrière.','Remettre comme au départ'))return;const n=await grand('Je remets tout en place',dep,(h,d)=>revient(h,depart(h),true,d))();dit(n?'C\'est comme au départ.':'C\'était déjà comme au départ.')}):null,
 avant.length?bouton('Revenir juste avant',async()=>{if(!await demande('Revenir juste avant ?',lHorloge(avant)+' comme avant le dernier « Remettre comme au départ ».','Revenir juste avant'))return;await grand('Je reviens en arrière',avant,async(h,d)=>{const r=await revient(h,JSON.parse(Pont.lit('avant-'+h.uid)).etat,false,d);Pont.ecrit('avant-'+h.uid,'');return r})();dit('C\'est revenu comme avant.')}):null,...carteMaj()]})}
$('voile').onclick=e=>{if(e.target==$('voile')&&ferme)ferme()};
document.addEventListener('visibilitychange',()=>visible(!document.hidden));
if(M.role&&M.horloges.length)page();else accueil();
majAuto();
