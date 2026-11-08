d = 'D:/GameDev/_wip/ch7/'


def patch(name, pairs):
    p = d + name
    s = open(p, encoding='utf8').read()
    for a, b in pairs:
        assert s.count(a) == 1, (name, a[:80])
        s = s.replace(a, b)
    open(p, 'w', encoding='utf8').write(s)


s = open(d + 'Ch7DirectorChores.cs', encoding='utf8').read()
i = s.index('            else if (job == m_Sweep)')
j = s.index('            else\n            {\n                m_StokeJob ??=')
sweep_new = '''            else if (job == m_Sweep)
            {
                // N-262: sweeping is the whole job now (taking the rubbish out is gone): the floor swept, "challenge complete".
                m_SweepJob ??= new Ch7Sweep(Random.Range(0, 1000));
                yield return m_ChorePanel.Play(Ch7ChorePanel.Kind.Sweep, m_SweepJob, L("ch7_chore_sweep"), L("ch7_chore_sweep_how"), L("ch7_chore_leave"), L("ch7_chore_done"), cursor, ended);
                if (m_SweepJob.Done || m_ChorePanel.LastSkipped)
                    m_SweepJob = null;
            }
'''
s = s[:i] + sweep_new + s[j:]
open(d + 'Ch7DirectorChores.cs', 'w', encoding='utf8').write(s)

patch('Ch7DirectorChores.cs', [
    ('''        /// <summary>The floor is swept and only the rubbish is left to take out (N-194): the sweeping job goes straight to the bin next time.</summary>
        bool m_SweptButBag;
''', ''),
    ('''            m_SweptButBag = false;
''', ''),
    ('''KitchenLooks(scrubbed, swept || m_SweptButBag, fed);''', '''KitchenLooks(scrubbed, swept, fed);'''),
])
print('ok')
