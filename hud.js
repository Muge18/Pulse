const studioBoxes={game:[24,124,1472,828],cam:[1520,58,376,212],chat:[1520,331,376,427],sub:[1520,817,376,85],alert:[1520,961,376,95]}
function slots66(h){
 if(!h.mirror)return studioBoxes
 return Object.fromEntries(Object.entries(studioBoxes).map(([id,[x,y,w,h]])=>[id,[1920-x-w,y,w,h]]))
}
const side68={broadcast:['Estatísticas do perfil',1060,66],finishline:['Combo e PP se FC',744,78],camframe:['Câmera superior',320,180],handframe:['Câmera de mãos',320,180],intro:['Ficha do mapa',680,196],duel:['Próxima posição',394,94],sidecard:['Perfil lateral',292,160],jukebox:['Faixa lateral',292,216],splits:['Placar compacto',292,174],ladder:['Top 50 global',292,426],drums:['Teclas verticais',158,230]}
const catalog={
 ...side68,
 forecast:['PP estimado',510,94],full:['PP se FC',228,88],timing:['Hit Error / UR',422,78],best:['Recorde local',350,88],pace:['KPS e BPM',258,90],
 player:['Perfil',980,140],beatmap:['Mapa detalhado',580,174],board:['Placar',552,138],tempo:['Ritmo',370,98],strain:['Dificuldade',396,132],duo:['Combo + PP',544,98],taps:['Rastro de teclas',374,128],
 pp:['PP',224,100,'PP ATUAL'],keys:['Teclas',424,106],song:['Música e capa',560,112],progress:['Tempo',560,56],
 combo:['Combo',220,100,'COMBO'],accuracy:['Precisão',244,100,'PRECISÃO'],score:['Pontuação',304,100,'PONTOS'],
 hits:['Acertos e erros',460,96],mods:['Mods',320,80,'MODS'],maxcombo:['Combo máximo',224,100,'MÁX. COMBO'], 'cover-art':['Capa',256,256],background:['Fundo',1920,1080]
}
function arrangement(i){
 const styles=[
 {song:[36,32],progress:[36,152],score:[1580,32],accuracy:[1580,144,1.24],mods:[1580,282,.95],keys:[1460,936],combo:[36,938],pp:[272,938],hits:[730,942]},
 {pp:[36,36],accuracy:[280,36],combo:[544,36],keys:[1460,936],progress:[36,988]},
 {song:[36,792],progress:[36,918],hits:[730,918],keys:[1460,918],pp:[36,36],combo:[272,36],maxcombo:[508,36],accuracy:[1640,36],score:[1318,36],mods:[1564,156]},
 {song:[26,938,.96],progress:[26,880,.96],pp:[580,938],combo:[818,938],accuracy:[1052,938],keys:[1456,938]},
 {score:[1584,24],accuracy:[1644,144],pp:[1664,264],combo:[1668,384],mods:[1568,506],keys:[1464,924],hits:[1428,802]},
 {song:[28,30,.78],progress:[28,124,.78],pp:[28,196],combo:[28,314],accuracy:[28,432],hits:[28,818,.9],keys:[28,934]},
 {song:[36,36,.88],score:[1580,36],pp:[36,940],keys:[1460,940]},
 {song:[34,30],progress:[34,148],pp:[34,932],combo:[268,932],accuracy:[502,932],hits:[774,932],keys:[1458,932]},
 {player:[470,8],strain:[24,284,.88],taps:[1520,476],duo:[688,952],hits:[40,966,.85],mods:[1606,952,.88]},
 {beatmap:[24,22],tempo:[775,22],board:[1344,22],player:[568,927,.8],taps:[1504,912],strain:[24,910]},
 {player:[470,10],beatmap:[28,893,.87],board:[1370,912,.94],progress:[701,955,.92],strain:[1536,230,.9],keys:[26,480,.9]},
 {beatmap:[26,28,.91],player:[615,16,.7],board:[1390,26,.9],strain:[28,898],tempo:[775,924],keys:[1464,934]},
 {beatmap:[24,5,.64],player:[426,5,.68],board:[1110,12,.69],timing:[570,865,.9],taps:[1180,834,.79],duo:[518,970,.9],tempo:[26,969,.86],mods:[1180,972,.95]},
 {player:[470,12],song:[30,32,.74],board:[1460,22,.78],strain:[28,900,.96],timing:[749,856],duo:[688,956],taps:[1516,904]},
 {player:[470,6],beatmap:[22,880,.96],board:[1350,912],pace:[1638,464],taps:[1520,575],tempo:[775,954],timing:[749,865]},
 {player:[36,16,.76],tempo:[802,20,.85],board:[1376,18,.93],song:[30,950,.9],progress:[575,984,1.37],keys:[1475,952]},
 {player:[830,8,.68],board:[1512,16,.69],song:[430,15,.7],taps:[437,819,.9],timing:[967,861,.9],pace:[1666,838,.79],duo:[918,967,.96],strain:[428,960,.82],tempo:[1560,968,.85]},
 {player:[470,15],song:[732,953,.82],pp:[28,946],combo:[268,946],hits:[1432,946],timing:[749,850]},
 {sidecard:[24,24],splits:[24,202],ladder:[24,490],jukebox:[1604,24],taps:[1596,799,.8],pace:[1638,952],timing:[749,982]},
 {sidecard:[1604,26],ladder:[1604,226],splits:[1604,876],jukebox:[24,24],drums:[24,716],pace:[24,966],timing:[749,982]},
 {sidecard:[26,32],drums:[26,410],jukebox:[26,834],splits:[1602,34],strain:[1612,896,.71],full:[1664,776],timing:[749,982]},
 {sidecard:[1604,26],splits:[1604,206],jukebox:[1604,834],drums:[1738,476],timing:[749,982]},
 {sidecard:[24,24],jukebox:[24,212],ladder:[24,613],splits:[1604,26],drums:[1738,386],strain:[1604,792,.73],pace:[1638,950],timing:[749,982]},
 {sidecard:[20,26],ladder:[20,214],duel:[20,666,.74],jukebox:[20,838],splits:[1608,28],taps:[1597,844,.79],timing:[749,982]},
 {sidecard:[1606,22],duel:[1606,204,.74],ladder:[1606,296],splits:[1606,880],drums:[26,440],jukebox:[24,26],timing:[749,982]},
 {player:[470,8],beatmap:[16,26,.76],board:[1484,22,.78],duel:[763,846],timing:[749,978],taps:[26,908],strain:[1500,906]},
 {song:[24,942],duel:[763,20],timing:[749,982],duo:[1352,942],drums:[1734,484],sidecard:[24,24]},
 {player:[470,18],duel:[24,28],ladder:[24,574],splits:[1604,26],jukebox:[1604,830],drums:[1738,410],timing:[749,982]},
 {song:[680,16],sidecard:[24,22],full:[1668,20],tempo:[1574,156,.86],keys:[1468,936],pp:[24,944],combo:[268,944],timing:[749,982]},
 {player:[470,8],strain:[28,205,.75],ladder:[24,320,1.05],jukebox:[24,836],splits:[1604,20],drums:[1734,420],timing:[749,982],full:[1666,942]},
 {player:[470,8],strain:[1596,205,.75],ladder:[1590,320,1.05],jukebox:[1604,836],splits:[24,20],drums:[24,420],timing:[749,982],full:[24,942]},
 {player:[430,4,1.08],broadcast:[430,12],intro:[24,18,.57],strain:[22,218,.81],ladder:[18,342,1.12],camframe:[1580,16],handframe:[1580,210],taps:[1580,430,.85],pace:[1640,568],timing:[749,984],finishline:[588,984]}
 ]
 let result={}
 for(let [id,[,w,h]] of Object.entries(catalog)){
 let [x,y,s=1]=styles[i][id]||[Math.floor((1920-w)/2),Math.floor((1080-h)/2)]
 result[id]={x,y,s,on:!!styles[i][id]}
 }
 for(let [id,[x,y]] of Object.entries({forecast:[1380,220],full:[26,224],timing:[749,829],best:[1540,360],pace:[1630,670]}))if(!styles[i][id])Object.assign(result[id],{x,y})
 if(i===12)for(let [id,[x,y]] of Object.entries({forecast:[915,165],full:[45,835],best:[52,168],pace:[1200,704]}))if(!styles[i][id])Object.assign(result[id],{x,y})
 for(let [id,[x,y]] of Object.entries({intro:[22,18],broadcast:[430,12],finishline:[588,984],camframe:[1580,16],handframe:[1580,210],duel:[763,24],sidecard:[24,24],jukebox:[1604,24],splits:[24,212],ladder:[24,440],drums:[1738,550]}))if(!styles[i][id])Object.assign(result[id],{x,y})
 return result
}
