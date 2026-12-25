"use strict";
// Shared calculations for the browser and offline checks. Rates always use counts.
const valid = c => ["Victory", "Defeat", "Withdrawn", "Completed", "Stopped"].includes(c.outcome);
const sum = (rows, f) => rows.reduce((s, r) => s + (f(r) || 0), 0);
const total = (rows, key) => sum(rows, c => c.totals[key]);
const proportion = (n, d) => d ? 100 * n / d : null;
const mean = a => a.length ? sum(a, x => x) / a.length : null;
function median(values) {
    const a = [...values].sort((x, y) => x - y);
    return a.length ? (a[Math.floor(a.length / 2)] + a[Math.floor((a.length - 1) / 2)]) / 2 : null;
}
function group(rows, key) {
    const buckets = new Map();
    for (const row of rows) {
        const k = key(row);
        if (!buckets.has(k)) buckets.set(k, []);
        buckets.get(k).push(row);
    }
    return buckets;
}
function stats(rows) {
    const ok = rows.filter(valid);
    const fights = ok.flatMap(c => c.fights);
    const trips = ok.flatMap(c => c.trips);
    const wins = fights.filter(b => b.outcome === "Victory").length;
    const count = key => ok.filter(c => c.outcome === key).length;
    const done = count("Victory") + count("Completed");
    const result = {
        ok: ok.length, incomplete: rows.length - ok.length, done,
        finish: proportion(done, ok.length), stopped: count("Stopped"),
        fights: fights.length, wins, win: proportion(wins, fights.length),
        rounds: median(fights.map(b => b.rounds)), returns: trips.length,
        wizard: fights.filter(b => b.wizardHp <= 0).length,
        companion: fights.filter(b => b.companionHp <= 0).length
    };
    for (const k of ["extractions","emergencies","injuries","recoveries","deaths","targetsMet",
                     "days","bankedGold","bankedMaterials","contractGold","hireGold","campusGold",
                     "campusMaterials","anchorsSpent","recruits","partyChanges","investments",
                     "equips","beltItems","missions","roadChoices","contractsAccepted",
                     "contractsPaid","objectivesDone","questsCompleted","questsUnlocked"]) {
        result[k] = total(ok, k);
    }
    return result;
}
function stable(obj) {
    if (Array.isArray(obj)) return obj.map(stable);
    if (!obj || typeof obj !== "object") return obj;
    return Object.fromEntries(Object.keys(obj).sort().map(k => [k, stable(obj[k])]));
}
function matchCases(before, after, ignore = "") {
    const identity = c => {
        const input = stable(c.input);
        if (ignore && input.expedition) delete input.expedition[ignore];
        return JSON.stringify([c.suite, input]);
    };
    const bins = group(before, identity);
    const pairs = [];
    let incomplete = 0;
    for (const c of after) {
        const prior = bins.get(identity(c))?.shift();
        if (!prior) continue;
        if (valid(prior) && valid(c)) pairs.push([prior, c]);
        else incomplete++;
    }
    const matched = pairs.length + incomplete;
    return {pairs, incomplete, matched, onlyBefore: before.length - matched, onlyAfter: after.length - matched};
}
function milestone(c, upgrade) {
    // Compare actual functional tiers so purchases and upgrades cannot be confused.
    let previous = c.initial?.buildings;
    for (const t of c.trips) {
        const next = t.balance.buildings;
        if (next && previous && Object.keys(next).some(k => upgrade ?
            previous[k] > 0 && next[k] > previous[k] : !previous[k] && next[k] > 0)) return t.trip;
        previous = next;
    }
    return null;
}
function series(rows) {
    const data = rows.filter(valid);
    const history = data.flatMap(c => [{trip:0, balance:c.initial, endDay:c.initial.day}, ...c.trips]);
    return [...group(history, x => x.trip)].sort(([a],[b]) => a-b).map(([trip, points]) => ({
        trip, count:points.length, day:mean(points.map(p => p.endDay)),
        gold:mean(points.map(p => p.balance.gold)), materials:mean(points.map(p => p.balance.materials)),
        deck:mean(points.map(p => p.balance.deck)), builds:mean(points.map(p => Object.keys(p.balance.buildings || {}).length))
    }));
}
function targets(rows, settings) {
    const s = stats(rows);
    const eligible = rows.filter(c => valid(c) && c.input.expedition.campus !== "off" && c.initial?.buildings);
    const first = eligible.map(c => milestone(c, true)).filter(Boolean);
    const goals = [
        ["extraction","Extracted",s.extractions], ["emergency","Emergency returns",s.emergencies],
        ["injury","Injuries",s.injuries], ["death","Companion deaths",s.deaths]
    ].map(([key,label,n]) => ({key,label,n,d:s.returns,value:proportion(n,s.returns),unit:"%"}));
    goals.push({key:"upgradeTrip",label:"First tier upgrade",n:first.length,d:eligible.length,
                value:median(first),unit:" trips"});
    return goals.map(g => {
        const [low, high] = settings[g.key];
        const late = g.key === "upgradeTrip" && eligible.some(c => c.trips.length >= high);
        const signal = g.value == null ? (late ? "No upgrade by target" : "No estimate")
            : g.value < low ? "Below" : g.value > high ? "Above" : "In range";
        return {...g, low, high, signal, small:(g.key === "upgradeTrip" ? g.n : g.d) < settings.minSample};
    });
}
if (typeof module !== "undefined") module.exports = {stats, matchCases, series, targets, milestone};
if (typeof document !== "undefined") start();

function start() {
    const $ = id => document.getElementById(id);
    const {current, before, targets:settings} = JSON.parse($("data").textContent);
    let reference = before;
    const all = current.cases;
    const labels = {
        pairs:"School pairs",regional:"Enemy lineups",circuit:"Map circuit",attrition:"Attrition",
        guild:"Guilds",equipment:"Equipment",strategy:"Strategy",growth:"Long campaigns"
    };
    const views = {
        overview:["Overview","Balance overview","M3 3h7v7H3z M14 3h7v7h-7z M3 14h7v7H3z M14 14h7v7h-7z"],
        combat:["Combat","Combat performance","M4 3l4 1 12 13-3 3L4 7z M14 17l4-4 M4 20l5-5 M15 8l4-4 2-1-1 4-4 4 M6 14l4 4"],
        journeys:["Expeditions","Expedition outcomes","M3 6l6-3 6 3 6-3v15l-6 3-6-3-6 3z M9 3v15 M15 6v15"],
        guild:["Progression","Guild progression","M3 21h18 M5 21V9l7-6 7 6v12 M9 21v-7h6v7 M4 10h16"],
        policies:["Decisions","Policy experiments","M3 6h18 M3 12h18 M3 18h18 M8 4v4 M16 10v4 M10 16v4"],
        compare:["Compare","Compare builds","M3 7h17l-4-4 M21 17H4l4 4 M20 7l-4 4 M4 17l4-4"],
        cases:["Case log","Case log","M4 4h16v16H4z M8 8h8 M8 12h8 M8 16h4"]
    };
    const esc = value => String(value ?? "").replace(/[&<>"']/g, c =>
        ({"&":"&amp;","<":"&lt;",">":"&gt;",'"':"&quot;","'":"&#39;"})[c]);
    const pretty = value => String(value || "Unknown").replaceAll("_", " ").replace(/\b\w/g, c => c.toUpperCase());
    const title = k => esc(Object.hasOwn(labels,k) ? labels[k] : pretty(k));
    const hero = k => esc(current.names[k] || pretty(k));
    const fmt = (n, digits=1) => n == null || !Number.isFinite(n) ? "n/a" :
        n.toLocaleString("en-US",{maximumFractionDigits:digits});
    const pct = n => n == null ? "n/a" : fmt(n) + "%";
    const ratio = (n,d) => pct(proportion(n,d));
    const empty = (text="No matching observations. Try a broader filter.") => `<div class="empty">${esc(text)}</div>`;
    const tag = (text,color="muted") => `<span class="tag ${color}">${esc(text)}</span>`;
    const dot = color => `<i class="dot ${color}"></i>`;
    const pill = (c) => tag(c.outcome, !valid(c) ? "gold" : ["Victory","Completed"].includes(c.outcome) ? "green" : "red");
    const block = (name,note,body,extra="") => `<section><div class="between"><h2>${name}</h2>${extra}</div>
        <p class="caption">${note}</p>${body}</section>`;
    const split = (a,b,even=false) => `<div class="split ${even ? "even":""}">${a}${b}</div>`;
    const cards = (...values) => `<div class="cards">${values.map(([label,value,note,tone=""]) =>
        `<div class="stat"><div class="label">${label}</div><b class="${tone}">${value}</b><small>${note}</small></div>`).join("")}</div>`;
    const table = (cols,rows) => !rows.length ? empty() : `<div class="scroll"><table>
        <thead><tr>${cols.map(c => `<th scope="col">${c}</th>`).join("")}</tr></thead>
        <tbody>${rows.map(row => `<tr>${row.map(cell => `<td>${cell}</td>`).join("")}</tr>`).join("")}</tbody></table></div>`;
    const button = (label,action,style="link") => `<button class="${style}" data-act="${esc(action)}">${label}</button>`;
    const unique = a => [...new Set(a)].sort();
    const ordered = [...Object.keys(labels), ...unique(all.map(c => c.suite)).filter(x => !Object.hasOwn(labels,x))];
    const suites = rows => ordered.filter(s => rows.some(c => c.suite === s));
    const fields = suites(all.filter(c => c.kind === "field"));
    const fixture = suites(all.filter(c => c.kind !== "field"));
    const defaults = () => ({school:"", companion:"", suite:"", result:"", roster:"", metric:"win",
                            axis:"equipment", term:"", field:fields[0] || "", page:0, subset:null});
    let state = defaults();
    const pairedBefore = new Map();
    const lastFoes = c => unique((c.fights.at(-1)?.foes || []).map(x=>x.name.replace(/_\d+$/, ""))).join(", ");
    let selected = [], view = reference ? "compare" : "overview", exportRows = [], groups = [];
    const option = (value,label,sel) => `<option value="${esc(value)}" ${sel===value?"selected":""}>${label}</option>`;
    function chooser(key,caption,items,label=esc,blank="") {
        return `<label>${caption}<select data-key="${key}">${blank ? option("",blank,state[key]) : ""}
            ${items.map(v => option(v,label(v),state[key])).join("")}</select></label>`;
    }
    function see(rows,text,style="link") {
        groups.push(rows);
        return button(text,"group:"+ (groups.length-1),style);
    }
    function goals(rows,caption="the selected suite") {
        return block("Guild targets","Provisional bands for "+caption+".",
            targets(rows,settings).map(g => {
                const upgrade = g.key === "upgradeTrip";
                const max = upgrade ? Math.max(7,g.value,g.high) : 100;
                const color = g.signal==="In range" ? "green" : g.signal==="No estimate" ? "muted":"gold";
                const text = g.value == null ? "n/a" : fmt(g.value)+g.unit;
                return `<div class="goal"><div class="between"><span>${g.label}</span><strong class="${color}">${text}</strong></div>
                    <div class="scale"><i style="left:${100*g.low/max}%;width:${100*(g.high-g.low)/max}%"></i>
                    ${g.value == null ? "" : `<b style="left:calc(${Math.min(100,100*g.value/max)}% - 2px);background:var(--${color})"></b>`}</div>
                    <div class="between"><small>${g.n} of ${g.d} ${upgrade?"guilds":"trips"} · ${g.low} to ${g.high}${g.unit}</small>
                    <small class="${color}">${g.signal}${g.small?" · sparse":""}</small></div></div>`;
            }).join("")+`<details><summary>How to read these bands</summary><p class="caption">Green marks the target. The marker shows the observed rate per returned expedition. Emergency returns count as extractions. Tier timing is the median among guilds observed upgrading an existing building. Sparse means fewer than ${settings.minSample} observations. Edit targets.json to set different bands.</p></details>`);
    }
    function overview(rows) {
        const ok = rows.filter(valid);
        const fieldName=fields.includes("guild")?"guild":fields[0];
        const g = rows.filter(c => c.suite === fieldName && c.kind === "field");
        const gStats = stats(g);
        const combat = rows.filter(c => c.kind === "combat");
        const fixed = stats(combat);
        const bad = rows.filter(c => !valid(c));
        const outcomes = suites(rows).map(name => {
            const list = rows.filter(c=>c.suite===name);
            const s = stats(list);
            const chunks = [[s.done,"green"],[s.ok-s.done,"red"],[s.incomplete,"gold"]];
            return see(list,`<span>${title(name)}<small>${s.ok} / ${list.length} scored</small></span>
                <div class="track">${chunks.filter(([n])=>n).map(([n,color]) => `<i style="flex:${n};background:var(--${color})"></i>`).join("")}</div>
                <b>${pct(s.finish)}</b>`,"barrow");
        }).join("");
        const main = block("Outcomes by suite","Bars include every case. Rates use scored cases. Select a row to inspect the runs.",
            `<div class="legend"><span>${dot("green")}Won or finished</span><span>${dot("red")}Lost or stopped</span><span>${dot("gold")}Incomplete</span></div>${outcomes || empty()}`);
        const issues = [...group(bad,c=>[c.suite,c.outcome,c.fights.at(-1)?.recipe || c.input.map,c.reason,lastFoes(c)].join("|")).values()]
            .sort((a,b)=>b.length-a.length).map(list => {
                const c=list[0], b=c.fights.at(-1);
                return [see(list,title(c.suite)),pill(c),esc(pretty(b?.recipe || c.input.map)),esc(lastFoes(c) || "n/a"),esc(c.reason.slice(0,65)),
                        list.length,button("Inspect","case:"+all.indexOf(c))];
            });
        return cards(["Scored cases",`${ok.length}<span> / ${rows.length}</span>`,`${bad.length} incomplete`],
                     combat.length ? ["Fixed battle wins",pct(fixed.win),`${fixed.wins} wins in ${fixed.fights} fights`,"green"] :
                         ["Field battle wins",pct(gStats.win),`${gStats.wins} wins in ${gStats.fights} fights`,"green"],
                     ["Guilds finished",`${gStats.done}<span> / ${gStats.ok}</span>`,fieldName?title(fieldName):"No field plan","blue"],
                     ["Guild returns",gStats.returns,`${gStats.targetsMet} met field targets`,"gold"])+
            split(main,fields.length?goals(g,title(fieldName)):duration(combat))+
            block("Review queue","Limits and errors are excluded from rates. Select the suite name for all affected cases or inspect the first one.",
                issues.length ? table(["Suite","Status","Map","Foes at last round start","Reason","Cases","Trace"],issues) : empty("No incomplete cases in this selection."),
                bad.length ? see(bad,`View all ${bad.length} →`) : tag("Clear","green"));
    }
    function duration(rows) {
        const rounds = rows.filter(valid).flatMap(c => c.fights.map(b => b.rounds));
        const bins = [3,6,9,12,15,20,30,Infinity];
        const q = [...rounds].sort((a,b)=>a-b);
        const p90 = q[Math.ceil(q.length*.9)-1];
        const counts = bins.map((end,i) => rounds.filter(n=>n>(bins[i-1]||0) && n<=end).length);
        return block("Fight duration","Scored battles by number of rounds. Limits are excluded.",!rounds.length ? empty() :
            `<div class="spark">${counts.map((count,i)=>`<div class="bin" style="height:${80*count/Math.max(...counts)}%">
            <b>${count}</b><span>${["1–3","4–6","7–9","10–12","13–15","16–20","21–30","31+"][i]}</span></div>`).join("")}</div><div class="between"><small>Median ${fmt(median(q))} rounds</small><small>90th percentile ${fmt(p90)}</small></div>`);
    }
    const combatMetrics = s => [s.ok,s.incomplete,s.fights,pct(s.win),fmt(s.rounds),s.wizard,s.companion];
    function performance(rows, key, label, heading) {
        const groups = [...group(rows,key)].map(([name,list])=>({name,list,s:stats(list)}));
        groups.sort((a,b)=>(a.s.win??101)-(b.s.win??101) || a.name.localeCompare(b.name));
        return table([heading,"Scored","Excluded","Fights","Win rate","Median rounds","Wizard down","Ally down"],
            groups.map(({name,list,s})=>[see(list,label(name)),...combatMetrics(s)]));
    }
    function schools(rows) {
        const buckets=[...group(rows,c=>c.input.school)].map(([name,list])=>({name,list,s:stats(list)}));
        buckets.sort((a,b)=>(a.s.win??101)-(b.s.win??101));
        return table(["School","Wins","Rate","Excluded"],buckets.map(({name,list,s})=>[
            see(list,esc(name)),s.wins+" / "+s.fights,pct(s.win),s.incomplete]));
    }
    function heat(rows) {
        const schools=unique(rows.map(c=>c.input.school));
        const companions=unique(rows.map(c=>c.input.companion));
        const matrix = companions.map(id => {
            const cohort=rows.filter(c=>c.input.companion===id);
            return `<tr><td>${see(cohort,hero(id))}</td>${schools.map(school=>{
                const matches=cohort.filter(c=>c.input.school===school);
                if (!matches.length) return "<td></td>";
                const s=stats(matches);
                const value = state.metric==="rounds"?s.rounds:state.metric==="down"?proportion(s.companion,s.fights):s.win;
                const color = value==null?"#342d25":state.metric==="rounds" ?
                    "rgba(143,183,254,"+Math.min(.62,value/35)+")" :
                    (state.metric==="win"?value:100-value) > 60 ? "#24594f" :
                    (state.metric==="win"?value:100-value) < 40 ? "#6a393e":"#584c32";
                const text = state.metric==="rounds" ? fmt(value):pct(value);
                const detail = `${s.ok}/${matches.length} scored`;
                groups.push(matches);
                return `<td><button data-act="group:${groups.length-1}" style="background:${color}" title="${hero(id)} · ${esc(school)} · ${detail}">${text}<small>${s.ok}/${matches.length}${s.incomplete?" !":""}</small></button></td>`;
            }).join("")}</tr>`;
        }).join("");
        return block("School and companion matrix","Each cell shows the selected measure and scored cases / planned cases. ! marks an incomplete case. Select a cell for the exact fixtures.",
            `<div class="scroll"><table class="heat"><thead><tr><th>Companion</th>${schools.map(s=>`<th>${esc(s)}</th>`).join("")}</tr></thead><tbody>${matrix}</tbody></table></div>`,
            chooser("metric","",["win","rounds","down"],k=>({win:"Win rate",rounds:"Median rounds",down:"Ally down rate"})[k]));
    }
    function combat(rows) {
        if (!fixture.length) return empty("This run contains only campaigns. See Expeditions for field battles.");
        if (!rows.length) return empty();
        const s=stats(rows);
        const route=rows[0].kind==="route";
        const fixed=rows.filter(c=>c.kind==="combat");
        const byEnemy = unique(rows.map(c=>c.input.roster)).length>1 || state.suite==="regional" || state.suite==="pairs";
        const groupsBy = byEnemy ? c=>c.input.roster+" · "+c.input.difficulty+"×" : c=>c.input.map;
        const stages = route ? block("Attrition by stage","Only parties that reached each stage are included. Knockouts can stop an otherwise victorious route.",
            table(["Stage","Map","Reached","Wins","Win rate","Wizard down","Ally down"], rows[0].input.follow.map((_,i)=>i+2).concat(1).sort((a,b)=>a-b).map(i=>{
                const attempts=rows.filter(c=>valid(c) && c.fights.length>=i);
                const fights=attempts.map(c=>c.fights[i-1]);
                const wins=fights.filter(b=>b.outcome==="Victory").length;
                return [see(attempts,"Stage "+i),esc(pretty(i===1 ? rows[0].input.map:rows[0].input.follow[i-2].map)),fights.length,wins,
                        ratio(wins,fights.length),fights.filter(b=>b.wizardHp<=0).length,fights.filter(b=>b.companionHp<=0).length];
            }))) : "";
        const grid = state.suite==="pairs" ? heat(rows) : "";
        return cards(["Battle wins",pct(s.win),`${s.wins} of ${s.fights} fights`,"green"],
                     ["Median rounds",fmt(s.rounds),"Per scored fight"],
                     [route?"Routes won":"Hero knockouts",route?pct(s.finish):s.wizard+s.companion,
                        route?`${s.done} of ${s.ok} chains`:`${s.wizard} wizard · ${s.companion} ally`,"blue"],
                     ["Incomplete",s.incomplete,`${rows.length} cases planned`,"gold"])+stages+
            split(duration(rows),block("Results by school","Ranked from lowest observed win rate.",schools(rows)),true)+
            (fixed.length?block("Enemy and map results","Select a row to inspect its cases. Knockouts count even in victories.",
             performance(fixed,groupsBy,x=>esc(pretty(x)),byEnemy?"Roster and strength":"Map")):"")+
            grid+block("Companion results","Compare on the same map, roster and difficulty before tuning a companion.",
                       performance(rows,c=>c.input.companion,hero,"Starting companion"));
    }
    function journeys(rows) {
        if (!fields.length) return empty("This run has no campaigns. See Combat for fixed battles.");
        if (!rows.length) return empty();
        const ok=rows.filter(valid), s=stats(rows);
        const trips = ok.flatMap(c=>c.trips);
        const fights = ok.flatMap(c=>c.fights.map(b=>({b,c})));
        const byMap = [...group(fights,x=>x.b.recipe || x.b.template || x.b.objective)].sort((a,b)=>b[1].length-a[1].length);
        return cards(["Battle wins",pct(s.win),`${s.wins} of ${s.fights} battles`,"green"],
                     ["Extraction",ratio(s.extractions,s.returns),`${s.emergencies} emergency returns`,"blue"],
                     ["Reached targets",ratio(s.targetsMet,s.returns),`${s.targetsMet} of ${s.returns} trips`],
                     ["Injuries",s.injuries,`${s.recoveries} recoveries · ${s.deaths} deaths`,"gold"])+
            split(block("Route outcomes","Every returned trip counts once, including a failed extraction.",
                table(["Trip","Returned","Extracted","Targets met","Injuries","Median days"],
                      [...group(trips,t=>t.trip)].sort(([a],[b])=>a-b).map(([trip,list])=>[
                      trip,list.length,ratio(list.filter(t=>t.extracted).length,list.length),
                      ratio(list.filter(t=>t.targetMet).length,list.length),list.filter(t=>t.injury>0).length,
                      fmt(median(list.map(t=>t.endDay-t.startDay)))]))),goals(rows))+
            block("Injuries by return type","Compare trips with a recorded injury. A difficult encounter can affect both the injury and the way home.",
                table(["Return type","Trips","Injuries","Rate","Median days","Gold banked"],
                      [...group(trips,t=>t.emergency?"Emergency":t.extracted?"Ordinary":"Failed extraction")].map(([name,list])=>{
                          const hurt=list.filter(t=>t.injury>0).length;
                          return [name,list.length,hurt,ratio(hurt,list.length),fmt(median(list.map(t=>t.endDay-t.startDay))),sum(list,t=>t.gold)];
                      })))+
            block("World outcomes","Starting seeds group the same geography. A terminal loss may have no return.",
                table(["Seed","Scored","Stopped","Excluded","Days","Returns","Injuries","Recalls","Anchors spent","Battles","Win rate"],
                    [...group(rows,c=>c.input.seed)].sort(([a],[b])=>a-b).map(([seed,list])=>{
                        const a=stats(list);
                        return [see(list,seed),a.ok,a.stopped,a.incomplete,a.days,a.returns,a.injuries,a.emergencies,a.anchorsSpent,a.fights,pct(a.win)];
                    })))+
            block("Field encounters","Includes terminal fights from stopped campaigns. Select a map for the guilds that encountered it.",
                table(["Map","Battles","Win rate","Median rounds","Wizard down","Ally down","Median moves"],
                      byMap.map(([map,list])=>{
                          const b=list.map(x=>x.b);
                          return [see([...new Set(list.map(x=>x.c))],esc(pretty(map))),b.length,
                                  ratio(b.filter(f=>f.outcome==="Victory").length,b.length),fmt(median(b.map(f=>f.rounds))),
                                  b.filter(f=>f.wizardHp<=0).length,b.filter(f=>f.companionHp<=0).length,
                                  fmt(median(b.map(f=>f.moveActions)))];
                      })))+duration(rows);
    }
    function chart(points) {
        if (points.length < 2) return empty("No recorded return yet.");
        const max = Math.ceil(Math.max(1,...points.map(p=>Math.max(p.gold,p.materials)))/100)*100;
        const x = i => 45 + 540*i/(points.length-1);
        const y = n => 195 - 175*n/max;
        return `<div class="legend"><span>${dot("gold")}Gold</span><span>${dot("blue")}Materials</span></div>
            <svg class="chart" viewBox="0 0 607 231" role="img" aria-label="Mean guild balances per return. Values in the adjacent table.">
            ${[0,.25,.5,.75,1].map(f=>`<path d="M45 ${y(f*max)}h540" stroke="#344151"/><text x="35" y="${y(f*max)+4}" text-anchor="end">${fmt(f*max)}</text>`).join("")}
            ${points.map((p,i)=>`<text text-anchor="middle" x="${x(i)}" y="218">${i===0?"Start":p.trip}</text>`).join("")}
            ${["gold","materials"].map((key,i)=>`<g stroke="var(--${i?"blue":"gold"})" fill="var(--panel)" stroke-width="2.5">
                <polyline fill="none" points="${points.map((p,j)=>x(j)+","+y(p[key])).join(" ")}"/>
                ${points.map((p,j)=>`<circle r="4" cx="${x(j)}" cy="${y(p[key])}"><title>${fmt(p[key])} ${key}, ${p.count} guilds</title></circle>`).join("")}</g>`).join("")}
            </svg>`;
    }
    function guild(rows) {
        if (!fields.length) return empty("This run has no campaigns. See Combat for fixed battles.");
        if (!rows.length) return empty();
        const s = stats(rows), ok=rows.filter(valid);
        const history=series(ok);
        const builds=ok.filter(c=>c.input.expedition.campus!=="off" && c.initial.buildings);
        const first=builds.map(c=>milestone(c,false)).filter(Boolean);
        const upgrades=builds.map(c=>milestone(c,true)).filter(Boolean);
        const decisions=ok.flatMap(c=>c.decisions.map(d=>({c,d})));
        const net = key => sum(ok,c=>c.final[key]-c.initial[key]);
        const quests=ok.filter(c=>c.input.expedition.quests!=="off");
        const worn=ok.flatMap(c=>c.trips.flatMap(t=>[...new Set(Object.values(t.loadouts || {}).flat())]
            .map(item=>({item,c,t}))));
        const gear=[...group(worn,x=>x.item)].sort((a,b)=>b[1].length-a[1].length).map(([id,list])=>{
            const users=[...new Set(list.map(x=>x.c))];
            return [see(users,esc(pretty(id))),users.length,list.length,
                ratio(list.filter(x=>x.t.extracted).length,list.length),ratio(list.filter(x=>x.t.injury>0).length,list.length)];
        });
        const count = kind => decisions.filter(x=>x.d.kind===kind).length;
        return cards(["Field gold",fmt(s.bankedGold),`${s.days?fmt(s.bankedGold/s.days):"n/a"} per day · ${s.days} days`,"gold"],
                     ["Field materials",fmt(s.bankedMaterials),`${s.campusMaterials} spent on campus`,"blue"],
                     ["Hired or rescued",s.recruits,`${s.hireGold} gold · ${s.partyChanges} swaps`],
                     ["Completed quests",quests.length?s.questsCompleted:"n/a",`${quests.length} guilds tracking quests`,"green"])+
            split(block("Treasury over time","Mean holdings after each return and recovery. Later trips include only guilds that reached them.",chart(history)),
                block("Guilds by trip","Average day, gold, materials and active deck size.",
                    table(["Trip","Guilds","Day","Gold","Stock","Deck"],history.map(p=>[p.trip||"Start",p.count,fmt(p.day),fmt(p.gold),fmt(p.materials),fmt(p.deck)]))))+
            split(block("Construction pace","Only guilds with campus spending enabled. Timing uses the first observed change in functional tiers.",
                table(["Milestone","Guilds","Median trip"],[["New building",first.length+" / "+builds.length,fmt(median(first))],
                      ["Higher tier",upgrades.length+" / "+builds.length,fmt(median(upgrades))]])+
                `<p class="caption">${s.investments} investments · ${count("skip_invest")} visits with no affordable legal tier</p>`+
                table(["Building","Investments","Gold","Materials"],[...group(decisions.filter(x=>x.d.kind==="invest"),x=>x.d.target)]
                    .map(([key,list])=>[see([...new Set(list.map(x=>x.c))],esc(pretty(key))),list.length,-sum(list,x=>x.d.gold),-sum(list,x=>x.d.materials)]))),
                block("Economy and quests","Totals across scored guilds. Net change includes world and calendar effects.",
                    table(["Flow","Amount"],[["Contract payouts",s.contractGold],["Campus cost",s.campusGold],["Recruitment cost",s.hireGold],
                    ["Net gold",fmt(net("gold"))],["Net materials",fmt(net("materials"))],["Campus and road decisions",s.missions+s.roadChoices],
                    ["Contracts paid / accepted",s.contractsPaid+" / "+s.contractsAccepted],
                    ["Guilds completing a quest",ratio(quests.filter(c=>c.totals.questsCompleted>0).length,quests.length)],
                    ["Quest unlocks",quests.length?s.questsUnlocked:"n/a"],["Objectives completed",quests.length?s.objectivesDone:"n/a"],
                    ["Equipped / belt items",s.equips+" / "+s.beltItems]])),true)+
            block("Equipment at departure","Each item counts once per returned trip. Companions and routes also differ. Use Decisions to compare matched equipment policies.",
                table(["Item","Guilds","Trips","Extraction rate","Injury rate"],gear))+
            block("Guild histories","Select a case to inspect purchases, skips and rewards.",
                  table(["Case","Seed","Result","Trips","Last day","Gold left","Stock left","Hires","Gear","Quests done"],
                        ok.map(c=>[caseLink(c),c.input.seed,pill(c),c.trips.length,c.final.day,c.final.gold,c.final.materials,c.totals.recruits,
                                  c.totals.equips,c.input.expedition.quests!=="off"?c.totals.questsCompleted:"n/a"])));
    }
    const axes = {equipment:"Equipment",quests:"Quest goals",campus:"Campus",recruitment:"Recruitment",
                  partyPolicy:"Party rotation",recovery:"Rest policy",waitForRecovery:"Wait for recovery",
                  reserveGold:"Gold reserve",draft:"Draft",travel:"Travel",returnPolicy:"Return policy"};
    function diff(a,b,unit="") {
        if (a==null || b==null) return "n/a";
        const d=b-a;
        return `<span class="${Math.abs(d)<.05?"muted":"blue"}">${d>.049?"+":""}${fmt(d)}${unit}</span>`;
    }
    function changes(pairs) {
        if (!pairs.length) return empty("No complete pairs for this comparison.");
        const [a,b]=[0,1].map(i=>stats(pairs.map(p=>p[i])));
        const kind=pairs[0][0].kind;
        const measures=[["Battle win rate","win","pp"],["Battles","fights"],["Median rounds","rounds"],
                        ["Wizard knockouts","wizard"],["Companion knockouts","companion"]];
        if (kind!=="combat") measures.unshift(["Finished plans","finish","pp"]);
        if (kind==="field") measures.push(["Returns","returns"],["Extractions","extractions"],["Extraction rate","extract","pp"],["Emergency returns","emergencies"],
            ["Injuries","injuries"],["Recoveries","recoveries"],["Companion deaths","deaths"],["Days","days"],
            ["Anchors spent","anchorsSpent"],["Gold banked","bankedGold"],["Materials banked","bankedMaterials"],
            ["Contract gold","contractGold"],["Building purchases","investments"],["Building costs","campusGold"],
            ["Hiring costs","hireGold"],["Recruits","recruits"],["Party changes","partyChanges"],["Gear changes","equips"],
            ["Contracts paid","contractsPaid"],["Objectives completed","objectivesDone"],["Quests completed","questsCompleted"]);
        for (const x of [a,b]) x.extract=proportion(x.extractions,x.returns);
        return table(["Measure","Before","After","Change"],measures.map(([label,key,unit])=>[
            label,unit?pct(a[key]):fmt(a[key]),unit?pct(b[key]):fmt(b[key]),diff(a[key],b[key],unit?" pp":"")]));
    }
    function policies(rows) {
        const key=state.axis;
        const indices=rows.filter(c=>c.kind==="field");
        const sets=group(indices,c=>String(c.input.expedition[key]));
        const options=[...sets.keys()].sort((a,b)=>sets.get(b).length-sets.get(a).length);
        if (options.length<2) return empty("This selection contains fewer than two policies.");
        if (!options.includes(state.control)) state.control=options.includes("off")?"off":options[0];
        const a=sets.get(state.control);
        const reports=options.filter(v=>v!==state.control).map(v=>({v,...matchCases(a,sets.get(v),key)}));
        exportRows=[...new Set(reports.flatMap(r=>r.pairs.flat()))];
        const visible=reports.filter(r=>r.matched);
        const entries=visible.map(r=>{
            const a=stats(r.pairs.map(p=>p[0])), b=stats(r.pairs.map(p=>p[1]));
            return [esc(r.v),r.pairs.length,r.incomplete,diff(a.win,b.win," pp"),diff(a.extractions,b.extractions),
                diff(a.injuries,b.injuries),diff(a.days,b.days),diff(a.bankedGold,b.bankedGold),
                diff(a.bankedMaterials,b.bankedMaterials)];
        });
        return block("Change from "+esc(state.control),"Each pair shares a suite and every input except the selected decision. Only pairs with two recorded results contribute. Positive changes mean more, including more costs. Rates can have different battle counts.",
            entries.length?table(["Policy","Pairs","Excluded pairs","Win rate","Extracted","Injuries","Days","Gold","Materials"],entries):
                empty("No inputs match on all other settings."),chooser("control","Before",options))+
            visible.map(r=>{
                const details = r.pairs.map(([a,b])=>[esc(a.input.seed),esc(a.input.shuffle),esc(a.input.school),
                    caseLink(a)+" "+pill(a),caseLink(b)+" "+pill(b),diff(a.totals.days,b.totals.days),diff(a.totals.injuries,b.totals.injuries)]);
                return block(esc(state.control)+" → "+esc(r.v),
                    `${r.pairs.length} scored pairs · ${r.incomplete} incomplete · ${r.onlyBefore+r.onlyAfter} unmatched cases. Field choices may change the route. Change in percentage points is marked pp.`,
                    `<details open><summary>Paired cases</summary>${table(["Seed","Shuffle","School","Before","After","Days","Injuries"],details)}</details>
                     <details><summary>All measures</summary>${changes(r.pairs)}</details>`);
            }).join("");
    }
    function compare(rows) {
        const load=button("Load snapshot","load","primary");
        if (!reference) return block("Compare with a previous run","Load an earlier snapshot.json as the starting point. This report supplies the new values. Files stay in your browser.",
            `<p>${load}</p><h3>Replay the baseline after a change</h3>
            <pre>python3 tools/combat_playtest/balance.py run playtest-results/after --replay tools/combat_playtest/baseline-v1.json.gz --jobs 3</pre>
            <p class="muted">The replay dashboard includes both snapshots. To compare choices within the same build, open Decisions.</p>`);
        const prev=reference.cases.filter(matches);
        const compared = unique([...rows,...prev].map(c=>c.suite)).map(key=>({key,...matchCases(
            prev.filter(c=>c.suite===key),rows.filter(c=>c.suite===key))}));
        const pairs=compared.flatMap(r=>r.pairs);
        const changeRows=pairs.map(([a,b])=>{
            pairedBefore.set(b,a);
            const x=stats([a]), y=stats([b]);
            return {suite:b.suite,before:a.number,after:b.number,school:b.input.school,companion:b.input.companion,
                    seed:b.input.seed,shuffle:b.input.shuffle,oldOutcome:a.outcome,newOutcome:b.outcome,
                    winsChange:y.wins-x.wins,roundsChange:sum(b.fights,f=>f.rounds)-sum(a.fights,f=>f.rounds),
                    battlesChange:y.fights-x.fights,extractionsChange:y.extractions-x.extractions,
                    daysChange:y.days-x.days,injuriesChange:y.injuries-x.injuries,bankedGoldChange:y.bankedGold-x.bankedGold,
                    bankedMaterialsChange:y.bankedMaterials-x.bankedMaterials,deathsChange:y.deaths-x.deaths,
                    investmentsChange:y.investments-x.investments,questsCompletedChange:y.questsCompleted-x.questsCompleted};
        });
        exportRows = changeRows;
        const fieldOnly = pairs.length>0 && pairs.every(([,c])=>c.kind==="field");
        const counts = fieldOnly ? ["Extractions","Injuries","Days"] : ["Wins gained","Wins lost"];
        const after = Object.values(current.meta)[0], old = Object.values(reference.meta)[0];
        return block(esc(reference.name)+" → "+esc(current.name),
            "Only exact inputs within the same suite are paired. Differences are after minus before. pp means percentage points.",
            `<code>${esc(old.fingerprint.slice(0,12))} → ${esc(after.fingerprint.slice(0,12))}</code>`,load)+
            cards(["Scored pairs",pairs.length,"Two recorded outcomes","green"],
                  ["Incomplete pairs",sum(compared,r=>r.incomplete),"Excluded from changes","gold"],
                  ["Only before",sum(compared,r=>r.onlyBefore),"No matching new case"],
                  ["Only after",sum(compared,r=>r.onlyAfter),"No matching old case"])+
            block("Changes by suite","Open suite details to see totals. Select an After case number to compare that pair.",
                table(["Suite","Pairs","Excluded",...counts,"Win rate","Median rounds","Finish rate"],
                compared.map(r=>{
                    const a=stats(r.pairs.map(p=>p[0])),b=stats(r.pairs.map(p=>p[1]));
                    const fixed=r.pairs[0]?.[1]?.kind==="combat";
                    const values=fieldOnly ? ["extractions","injuries","days"].map(k=>r.pairs.length?diff(a[k],b[k]):"n/a") :
                        fixed ? [r.pairs.filter(([x,y])=>x.outcome!=="Victory" && y.outcome==="Victory").length,
                                 r.pairs.filter(([x,y])=>x.outcome==="Victory" && y.outcome!=="Victory").length] :
                            ["n/a","n/a"];
                    return [title(r.key),r.pairs.length,r.incomplete,...values,diff(a.win,b.win," pp"),
                        diff(a.rounds,b.rounds),fixed?"n/a":diff(a.finish,b.finish," pp")];
                }))+
                compared.filter(r=>r.pairs.length).map(r=>`<details><summary>${title(r.key)} details</summary>${changes(r.pairs)}
                    ${table(["Before","After","Old result","New result","Seed","Shuffle","School","Companion",
                             ...(r.pairs[0][1].kind==="field"?["Injury change","Days change"]:["Rounds change"])],
                      r.pairs.map(([a,b])=>["#"+a.number,caseLink(b),pill(a),pill(b),b.input.seed,b.input.shuffle,esc(b.input.school),hero(b.input.companion),
                          ...(b.kind==="field"?[diff(a.totals.injuries,b.totals.injuries),diff(a.totals.days,b.totals.days)]:
                              [diff(sum(a.fights,f=>f.rounds),sum(b.fights,f=>f.rounds))])]))}</details>`).join(""));
    }
    function caseLink(c) {
        return button("#"+c.number,"case:"+all.indexOf(c));
    }
    function cases(rows) {
        const size = 45;
        const pages = Math.max(1,Math.ceil(rows.length/size));
        state.page = Math.min(state.page,pages-1);
        const data = rows.slice(state.page*size,(state.page+1)*size).map(c=>{
            const s=stats([c]);
            return [caseLink(c),title(c.suite),pill(c),esc(c.input.school),hero(c.input.companion),c.input.seed,
                c.input.shuffle,valid(c)?s.wins+" / "+s.fights:"n/a",c.kind==="field"&&valid(c)?s.returns:"n/a",
                esc(c.reason.slice(0,55))];
        });
        return block("Individual reports","Select a case number for its exact inputs, battle history and replay command.",
            table(["Case","Suite","Outcome","School","Companion","Seed","Shuffle","Wins / fights","Returns","Reason"],data),
            state.subset ? button("Clear selection","clear"):"")+
            `<div class="between"><small>${rows.length} cases · page ${state.page+1} of ${pages}</small><div class="buttons">
              <button data-act="prev" ${state.page===0?"disabled":""}>Previous</button>
              <button data-act="next" ${state.page+1>=pages?"disabled":""}>Next</button></div></div>`;
    }
    function dialog(name,body) {
        $("inside").innerHTML=`<h2 id="caseTitle">${name}</h2>${body}`;
        $("detail").showModal();
        $("detail").scrollTop=0;
    }
    function inspect(c) {
        const prior=pairedBefore.get(c);
        const dir=current.locations[c.suite];
        const path=dir==="."?"":(dir || c.suite)+"/";
        const file=path+String(c.number).padStart(6,"0")+".json";
        const relative=current.relative?current.relative+"/"+path:current.name+"/"+path;
        const cmd="python3 tools/combat_playtest/run.py --replay '"+relative.replaceAll("'","'\\''")+"' --case "+c.number+" --logs";
        const fights=c.fights.map(f=>[f.trip,esc(f.fieldCompanion?current.names[f.fieldCompanion]||f.fieldCompanion:"Unknown"),
            esc(pretty(f.recipe)),esc(f.objective),pill(f),f.rounds,f.wizardHp,f.companionHp,f.moveActions,f.lastMove||"None"]);
        const t=c.trips.map(t=>[t.trip,esc(current.names[t.companion]||t.companion),t.steps,c.fights.filter(f=>f.trip===t.trip).length,t.extracted?"Yes":"No",
            t.emergency?"Yes":"No",t.injury,t.endDay,t.balance.gold,t.balance.materials]);
        const closing=c.fights.filter(f=>f.closing?.length).map(f=>`<details ${f.outcome==="Limit"?"open":""}>
            <summary>${esc(f.outcome)} in ${esc(pretty(f.recipe))} · final actions</summary>
            <p class="caption">Last round start · ${(f.foes || []).map(x=>esc(x.name)+" ("+fmt(x.hp)+" HP)").join(", ") || "No enemies recorded"}</p>
            ${table(["Round","Actor","Action","Target","Detail"],f.closing.map(a=>[a.round,esc(a.actor),esc(a.action),esc(a.target),esc(a.detail)]))}</details>`).join("");
        const gear=c.trips.flatMap(t=>Object.entries(t.loadouts||{}).map(([id,items])=>[t.trip,hero(id),items.map(x=>esc(pretty(x))).join(", ")||"None"]));
        const decisions=c.decisions.map(d=>[d.trip,esc(d.kind),esc(d.target),esc(d.detail),d.gold,d.materials]);
        dialog(title(c.suite)+" · case "+c.number,
            `<p>${pill(c)} &nbsp; ${esc(c.reason)}</p><p>${esc(c.input.school)} · ${hero(c.input.companion)} · Seed ${c.input.seed} · Shuffle ${c.input.shuffle}</p>
            ${prior?`<details open><summary>Before #${prior.number} · ${esc(prior.outcome)} → ${esc(c.outcome)}</summary>${changes([[prior,c]])}</details>`:""}
            ${!valid(c)?'<p class="gold">Excluded from all balance rates and paired changes.</p>':""}
            ${dir && c.outcome!=="Pending"?`<a href="${esc(encodeURI(file))}" target="_blank" rel="noopener">Open raw report ↗</a>`:""}
            <details><summary>Expanded inputs</summary><pre>${esc(JSON.stringify(c.input,null,2))}</pre></details>
            <h3>Replay from the project root</h3><pre>${esc(cmd)}</pre>
            ${fights.length?`<h3>Fights</h3>${table(["Leg","Ally","Map","Objective","Outcome","Rounds","Wizard HP","Ally HP","Moves","Last move round"],fights)}
            <small>Moves count logged move actions. Last move is the round of the last such action.</small>${closing}`:""}
            ${t.length?`<h3>Returns</h3>${table(["Trip","Ally","Steps","Fights","Out","Recall","Injury","Day","Gold","Stock"],t)}`:""}
            ${gear.length?`<details><summary>Equipment at departure</summary>${table(["Trip","Hero","Loadout"],gear)}</details>`:""}
            ${decisions.length?`<h3>Decisions</h3>${table(["Trip","Choice","Target","Detail","Gold","Materials"],decisions)}`:""}`);
    }
    function matches(c) {
        const p=c.input;
        return (!state.school || state.school===p.school) && (!state.companion || state.companion===p.companion)
            && (!state.suite || state.suite===c.suite) && (!state.roster || state.roster===p.roster)
            && (!state.result || (state.result==="Incomplete" ? !valid(c) : state.result===c.outcome))
            && (!state.subset || state.subset.has(c));
    }
    function controls() {
        let html=chooser("school","School",unique(all.map(c=>c.input.school)),esc,"All schools")+
            chooser("companion","Companion",unique(all.map(c=>c.input.companion)),hero,"All starters");
        if (view==="combat") {
            if (!fixture.includes(state.suite)) state.suite=fixture[0]||"";
            const rosters=unique(all.filter(c=>c.suite===state.suite).map(c=>c.input.roster));
            if (fixture.length) html+=chooser("suite","Suite",fixture,title);
            if (rosters.length>1) html+=chooser("roster","Enemy",rosters,x=>esc(pretty(x)),"All rosters");
        }
        if (view==="journeys" || view==="guild") {
            if (!fields.includes(state.suite)) state.suite=state.field;
            if (fields.length) html+=chooser("suite","Suite",fields,title);
        }
        if (view==="policies") {
            const available=Object.keys(axes).filter(k=>fields.some(name=>
                unique(all.filter(c=>c.suite===name).map(c=>c.input.expedition[k])).length>1));
            if (!available.includes(state.axis)) state.axis=available[0]||"equipment";
            if (available.length) html+=chooser("axis","Decision",available,k=>axes[k]);
        }
        if (view==="cases" || view==="compare") {
            const choices=view==="compare"&&reference?unique([...suites(all),...reference.cases.map(c=>c.suite)]):suites(all);
            html+=chooser("suite","Suite",choices,title,"All suites");
        }
        if (view==="cases") html+=chooser("result","Outcome",["Incomplete",...unique(all.map(c=>c.outcome))],esc,"All results");
        return html;
    }
    function show() {
        groups=[];
        pairedBefore.clear();
        const filters=controls();
        selected=all.filter(matches);
        if (view==="policies") selected=selected.filter(c=>c.kind==="field" &&
            unique(all.filter(x=>x.suite===c.suite).map(x=>x.input.expedition[state.axis])).length>1);
        if ((view==="journeys" || view==="guild") && !fields.length || view==="combat" && !fixture.length) selected=[];
        exportRows=selected;
        document.querySelector("h1").textContent=views[view][1];
        $("filters").innerHTML=filters+`<small>${selected.length} of ${all.length} cases</small>`;
        document.querySelectorAll("nav button").forEach(b=>{
            b.classList.toggle("active",b.dataset.act==="nav:"+view);
            if (b.classList.contains("active")) b.setAttribute("aria-current","page");
            else b.removeAttribute("aria-current");
        });
        $("content").innerHTML=({overview,combat,journeys,guild,policies,compare,cases})[view](selected);
        $("export").disabled=!exportRows.length;
        $("export").textContent=view==="compare" && reference?"Export changes":"Export CSV";
        $("note").textContent="Results describe the automated player. A stopped campaign counts as observed. Limits, errors, timeouts and missing reports do not enter rates. Filters use the starting companion.";
    }
    function navigate(to, subset=null) {
        const {school,companion,field}=state;
        state={...defaults(),school,companion,field,subset};
        view=to;
        show();
        window.scrollTo(0,0);
    }
    function csv() {
        const rows=exportRows.map(c=>{
            if (!c.input) return c;
            const {expedition,follow,...args}=c.input;
            const s=stats([c]);
            return {suite:c.suite,number:c.number,kind:c.kind,...args,...expedition,follow:follow?JSON.stringify(follow):"",
                    outcome:c.outcome,reason:c.reason,scored:valid(c),
                    battles:valid(c)?s.fights:"",wins:valid(c)?s.wins:"",medianRounds:s.rounds,
                    wizardKnockouts:valid(c)?s.wizard:"",allyKnockouts:valid(c)?s.companion:"",
                    ...(valid(c)?c.totals:{})};
        });
        const keys=[...new Set(rows.flatMap(r=>Object.keys(r)))];
        const cell=v=>{
            let t=String(v??"");
            if (typeof v==="string" && /^[\s]*[=+@-]/.test(t)) t="'"+t;
            return '"'+t.replaceAll('"','""')+'"';
        };
        const data=[keys,...rows.map(r=>keys.map(k=>r[k]))].map(line=>line.map(cell).join(",")).join("\r\n");
        const a=document.createElement("a");
        a.href=URL.createObjectURL(new Blob([data],{type:"text/csv;charset=utf-8"}));
        a.download="balance-"+view+".csv";
        a.click();
        setTimeout(()=>URL.revokeObjectURL(a.href),1000);
    }
    const meta=Object.values(current.meta)[0];
    const stamp=Object.values(current.meta).map(m=>m.started).filter(Boolean).sort()[0] || "";
    $("stamp").textContent=current.name+"  /  "+stamp.slice(0,4)+"."+stamp.slice(4,6)+"."+stamp.slice(6,8);
    $("build").innerHTML=`<div><strong>Local report</strong>Build ${esc(meta.revision.slice(0,8))}<br>${esc(meta.fingerprint.slice(0,12))}</div>`+
        button("Run details","about","");
    document.querySelector("nav").innerHTML=Object.entries(views).map(([key,[name,,path]])=>
        (key==="compare"?'<div class="label">Analysis</div>':"")+
        button(`<svg viewBox="0 0 24 24" aria-hidden="true"><path d="${path}"/></svg>${name}`,"nav:"+key,"")).join("");
    $("reset").onclick=()=>{state=defaults(); show();};
    $("export").onclick=csv;
    document.addEventListener("change",e=>{
        const key=e.target.dataset.key;
        if (!key) return;
        state[key]=e.target.value;
        state.page=0;
        if (key==="suite") {
            state.roster="";
            if (fields.includes(state.suite)) state.field=state.suite;
        }
        if (key==="axis") state.control="";
        show();
    });
    document.addEventListener("click",e=>{
        const action=e.target.closest("button")?.dataset.act;
        if (!action) return;
        const [cmd,id]=action.split(":");
        if (cmd==="nav") navigate(id);
        if (cmd==="case") inspect(all[Number(id)]);
        if (cmd==="group") navigate("cases",new Set(groups[Number(id)]));
        if (cmd==="clear") navigate("cases");
        if (cmd==="next" || cmd==="prev") {
            state.page+=cmd==="next"?1:-1;
            show();
        }
        if (cmd==="load") $("file").click();
        if (cmd==="about") dialog("Run details",`<p>${esc(current.name)} · ${all.length} cases</p>
            <p>Game inputs and engine</p><pre>${esc(meta.fingerprint)}\n${esc(meta.engine)}</pre>
            ${table(["Suite","Cases","Start","Revision"],suites(all).map(name=>[title(name),all.filter(c=>c.suite===name).length,
                esc(current.meta[name].started),esc(current.meta[name].revision.slice(0,9))]))}
            <h3>Working targets</h3><pre>${esc(JSON.stringify(settings,null,2))}</pre>
            <p>Repeated shuffles share the same map seed. Small sample results are leads for testing. No finale sequences are scheduled.</p>`);
    });
    $("file").onchange=async e=>{
        const file=e.target.files[0];
        if (!file) return;
        e.target.value="";
        try {
            const source=JSON.parse(await file.text());
            if (source.format!==current.format || !Object.values(source.meta)[0].fingerprint ||
                !source.cases.length || !source.cases.every(c=>typeof c.suite==="string" &&
                    Number.isSafeInteger(c.number) && typeof c.input?.school==="string" &&
                    Array.isArray(c.trips) && Array.isArray(c.fights) && c.totals)) throw Error();
            const previous=reference;
            reference=source;
            try { show(); } catch(err) {reference=previous;show();throw err;}
        } catch {
            dialog("Could not read this file","<p>Choose a snapshot.json generated by the balance runner.</p>");
        }
    };
    show();
}
