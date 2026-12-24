"""camps_paired.py LL_DIR: Fire's change from the leap, camp by camp: clear time where both variants cleared, and deaths."""
import csv, glob, random, sys
S = sys.argv[1]
rows={'leap':[], 'noleap':[]}
for v in rows:
    for p in glob.glob(f'{S}/c/{v}-*.csv'): rows[v]+=list(csv.DictReader(open(p)))
key=lambda r:(r['seed'],r['faction'],r['class'],r['banked'],r['fighter'],r['weapon'],r.get('kind') or r.get('camp'))
A={key(r):r for r in rows['leap']}; B={key(r):r for r in rows['noleap']}
def ci(d):
    seeds=sorted(d); rnd=random.Random(1); xs=[]
    f=lambda ss:(lambda l:sum(l)/len(l))([x for s in ss for x in d[s]])
    for _ in range(4000): xs.append(f([rnd.choice(seeds) for _ in seeds]))
    xs.sort(); return f"{f(seeds):+.2f} ({xs[100]:+.2f} to {xs[3899]:+.2f}) n={sum(map(len,d.values()))}"
for g in [('normal','0','duelist'),('normal','0','brawler'),('normal','6','duelist'),('elite','12','duelist')]:
  for w in('axe','sword'):
    t={};dd={};only=[0,0]
    for k in A:
        if k[1]!='fire' or k[2:6]!=(*g,w) or k not in B: continue
        a,b=A[k],B[k]; s=int(k[0])
        dd.setdefault(s,[]).append(100*((a['outcome']=='died')-(b['outcome']=='died')))
        only[0]+=a['outcome']=='died' and b['outcome']!='died'; only[1]+=b['outcome']=='died' and a['outcome']!='died'
        if a['outcome']==b['outcome']=='cleared': t.setdefault(s,[]).append((int(a['ticks'])-int(b['ticks']))/20)
    print(*g,w,'clear time, cleared in both',ci(t),'| deaths points',ci(dd),'| died only with/without',only)
