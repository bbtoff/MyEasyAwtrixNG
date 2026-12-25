// Remplace le pont Android pendant les essais dans un navigateur
window.Pont={version:()=>window.fausseVersion||'1.0.7',majPage(){window.pageOuverte=true},majFiche:id=>{fetch('/maj').then(r=>r.text()).then(r=>{const i=r.indexOf(',');fini(id,+r.slice(0,i),r.slice(i+1))})},
lit:n=>localStorage.getItem(n),ecrit:(n,t)=>{try{localStorage.setItem(n,t);return true}catch(e){return false}},
depart:n=>{const x=new XMLHttpRequest();x.open('GET','/base-'+n.replace(/[^\w-]/g,'_')+'.json',false);x.send();return x.status==200?x.responseText:null},
demande:(id,h,m,c,t,b,d)=>{fetch('/demande',{method:'POST',body:[h,m,c,t||'',d,b==null?'-':b].join('\n')}).then(r=>r.text()).then(r=>{const i=r.indexOf(',');fini(id,+r.slice(0,i),r.slice(i+1))})},
cherche:id=>{fetch('/cherche').then(r=>r.text()).then(t=>{const o={};t.split('\n').filter(Boolean).forEach(l=>{const p=l.split('\t');o[p[0]]=p[1]});fini(id,200,btoa(unescape(encodeURIComponent(JSON.stringify(o)))))})}};
