export function movementBreakdown(rows, money, name) {
    const fields = money ? ['valueIncrease','valueDecrease'] : ['quantityIncrease','quantityDecrease'];
    const locations = rows.map((row, index) => ({ id: index, name: name(row), up: Number(row.totals[fields[0]] ?? 0), down: Number(row.totals[fields[1]] ?? 0) }));
    const up = locations.reduce((s,r)=>s+r.up,0), down = locations.reduce((s,r)=>s+r.down,0);
    const greens = ['#376B45','#548952','#78A66A','#286B59','#8BB68C','#467D75','#638C3F'];
    const reds = ['#A53D43','#C05B58','#D68A80','#873E51','#B96A79','#D29887','#9F4E65'];
    const segments = ['up','down'].flatMap(direction=>locations.filter(r=>r[direction]>0).map(r=>({id:`${direction}-${r.id}`, location:r.name, direction, value:r[direction], color:(direction==='up'?greens:reds)[r.id%7], border:direction==='up'?'#B18424':'#4776B2'})));
    return {locations,up,down,total:up+down,segments};
}
