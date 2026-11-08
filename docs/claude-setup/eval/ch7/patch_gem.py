p='D:/GameDev/_wip/ch7/Ch7Builder3.cs'
s=open(p,encoding='utf8').read()
a='''            Ch7Model("SM_StrawSpill", straw.transform);'''
assert s.count(a)==1
s=s.replace(a,a+'''
            // The hidden emerald (the user: behind the tree the Scarecrow hung in): north of the trunk, away from the yard, a hand's width clear of the pit's kerb (outer edge 1.53 m), on the
            // paving; the trunk and the kitchen keep it from nearly all the yard. East of the maze's wall, so it can be reached with the maze up or down. Not solid (HideEmerald). Number 9 in the count, after ch6_screen.
            HideEmerald(far, Ch7Director.k_TreeAt + new Vector3(0f, 0.3f, 1.9f), 7, order: 9);''')
open(p,'w',encoding='utf8').write(s)
