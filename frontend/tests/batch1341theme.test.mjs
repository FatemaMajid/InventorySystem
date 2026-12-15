import assert from 'node:assert/strict';
import {readFileSync,readdirSync} from 'node:fs';
const read=p=>{
 const text=readFileSync(new URL(p,import.meta.url),'utf8');
 if(p.endsWith('/InventoryRecommendations.jsx')){const base=p.slice(0,p.lastIndexOf('/')+1);return [text,...['RecommendationPlan','RecommendationFindings','RecommendationTargets'].map(name=>readFileSync(new URL(`${base}../${name}/${name}.jsx`,import.meta.url),'utf8'))].join('\n');}
 if(!p.endsWith('/ConsolidatedDashboard.jsx'))return text;
 const base=p.slice(0,p.lastIndexOf('/')+1);
 return [text,...['SelectField','TotalsCard','TypeMetricBreakdown','OutsideRingTooltip','MovementDonut','CategoryCards','ComparisonChart','ResultSection','InventoryTypeDetailsDialog','AdditionalInventoryIndicators','BranchComparisonTable'].map(name=>readFileSync(new URL(`${base}../${name}/${name}.jsx`,import.meta.url),'utf8'))].join('\n');
};
const css=read('../src/styles/variables.css');
const [light,dark]=css.split('[data-theme="dark"] {').map(s=>Object.fromEntries([...s.matchAll(/--color-([\w-]+):\s*(#[\da-f]{6});/gi)].map(m=>[m[1],m[2]])));
const lum=hex=>[.2126,.7152,.0722].reduce((v,w,i)=>{const x=parseInt(hex.slice(1+i*2,3+i*2),16)/255;return v+w*(x<=.04045?x/12.92:((x+.055)/1.055)**2.4)},0);
const contrast=(a,b)=>{const x=lum(a),y=lum(b);return (Math.max(x,y)+.05)/(Math.min(x,y)+.05)};
let n=0;const check=(v,msg)=>{assert.ok(v,msg);n++};
for(const bg of ['background','surface','surface-secondary','surface-tertiary','primary-soft']){
 for(const fg of ['text-primary','text-secondary','text-muted','primary','primary-dark','success-dark','danger-dark','warning-dark','blue-dark','teal-dark','coral-dark','purple-dark','amber-dark','sage-dark','olive-dark','yellow-dark','highlight-dark'])check(contrast(dark[fg],dark[bg])>=4.5,`${fg} on ${bg}`);
}
for(const bg of ['primary','primary-hover','teal','warning','success-dark','danger-dark'])check(contrast(dark['on-accent'],dark[bg])>=4.5,`accent label on ${bg}`);
for(const c of ['success','danger','warning','blue','teal','purple','coral','amber','sage','olive','yellow','highlight'])check(contrast(dark[`${c}-dark`],dark[`${c}-light`])>=4.5,`status ${c}`);
check(contrast(dark['sidebar-active-text'],dark['sidebar-active'])>=4.5,'sidebar active');
check(contrast(dark['sidebar-muted'],dark.sidebar)>=4.5,'sidebar muted');
check(contrast(dark['scroll-thumb'],dark['scroll-track'])>=3,'scrollbar');
check(light['on-accent']===light['text-white'],'light text remains white');
check(read('../src/components/UI/Icon/Icon.module.css').includes('background-color: currentColor;'),'semantic icons');
const globals=read('../src/styles/globals.css');for(const token of ['color-scheme: dark','input::placeholder','select option','recharts-default-tooltip','recharts-legend-item-text','recharts-tooltip-cursor'])check(globals.includes(token),token);
check(read('../src/modules/inventory/components/Dashboard/InventoryRecommendations/InventoryRecommendations.module.css').includes(':global([data-theme="dark"]) .toggle'),'recommendations dark');
check(read('../src/modules/inventory/components/Dashboard/PotentialMatches/PotentialMatches.module.css').includes(':global([data-theme="dark"]) .score.medium'),'match status dark');
check(read('../index.html').includes('content="Batch13.41 Rev3"'),'build marker');
check(!read('../src/modules/inventory/components/Dashboard/ConsolidatedDashboard/ConsolidatedDashboard.jsx').includes('labels.chartHint'),'remove movement chart caption');
console.log(`Batch13.41 Rev3 dark theme token contrast and style checks: ${n}/${n} PASS`);
