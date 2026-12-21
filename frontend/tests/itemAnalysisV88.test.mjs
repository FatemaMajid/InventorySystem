import test from "node:test";
import assert from "node:assert/strict";
import {makeAuditor} from "../src/modules/inventory/screens/ItemAnalysis/model/matching.js";
const guide={main:[{code:"1",name:"الملابس الشتوية"},{code:"2",name:"الملابس الصيفية"},{code:"999",name:"اصناف الفروع"}],sub:[{code:"211",mainCode:"2",name:"ولادي صيفي"},{code:"2113",mainCode:"2",name:"شبابي صيفي Y-10001-11500 ----"},{code:"212",mainCode:"2",name:"بناتي صيفي G-"},{code:"111",mainCode:"1",name:"ولادي شتوي"},{code:"99901",mainCode:"999",name:"الغزالية"},{code:"99902",mainCode:"999",name:"الجمعية"}],entries:[]};
const audit=makeAuditor(guide);
const row={code:"21110403",main:"2",sub:"211",name:"بجامة ولادي صيفي"};
for(const category of ["ولادي صيفي","صيفي ولادي","بجامة ولادي صيفي","الولادي الصيفي","ولادي.صيفي"]){test(category,()=>assert.equal(audit({...row,category}).result,"match"));}
for(const category of ["ولادي شتوي","بناتي صيفي","شبابي صيفي"]){test(category,()=>assert.equal(audit({...row,category}).result,"review"));}
test("missing and unknown remain distinct",()=>{assert.equal(audit({...row,category:""}).result,"missing");assert.equal(audit({...row,category:"عام"}).result,"unknown");});
test("longer youth category",()=>assert.equal(audit({...row,code:"21130001",sub:"2113",category:"صيفي شبابي",name:"قميص شبابي"}).result,"match"));
test("branch categories",()=>{const r={main:"999",sub:"99901",code:"99901920003",name:"فستان"};assert.equal(audit({...r,category:"اصناف الغزالية الملابس"}).result,"match");assert.equal(audit({...r,category:"اصناف الجمعية الملابس"}).result,"review");});

for(const category of ["بجامة ولادي صيني","بجامة ولادي","ولادي صيني"]){test(category,()=>assert.equal(audit({...row,name:"بجامة بيبي",alias:"CK-12303",category}).result,"match"));}
for(const category of ["بجامة بناتي","بجامة ولادي شتوي"]){test(category,()=>assert.equal(audit({...row,name:"بجامة بيبي",category}).result,"review"));}
test("ambiguous audience stays unknown",()=>assert.equal(audit({...row,category:"ولادي بناتي"}).result,"unknown"));
