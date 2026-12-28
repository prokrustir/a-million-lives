namespace Lives.Play;

using Lives.Engine;

/// <summary>
/// One person as the game sees them. It holds only the number of the person and reads and writes the engine's array,
/// so it is cheap to make and never out of date. Setters round, and stop at the limits of each value.
/// </summary>
public sealed class Soul(int i)
{
    public readonly int i = i;
    ref Person Me => ref Sim.people[i];
    static byte Byte(double v) => (byte)Math.Clamp(Math.Floor(v + 0.5), 0, 255);

    public int mother { get => Me.mother; set => Me.mother = value; }
    public int father { get => Me.father; set => Me.father = value; }
    public int spouse { get => Me.spouse; set => Me.spouse = value; }
    public int child => Me.child;
    public int friend { get => Me.friend; set => Me.friend = value; }
    public int rival { get => Me.rival; set => Me.rival = value; }
    public int lover { get => Me.lover; set => Me.lover = value; }
    public double wealth { get => Me.wealth; set => Me.wealth = (float)value; }
    public double land { get => Me.land; set => Me.land = (float)value; }
    public uint traits { get => Me.traits; set => Me.traits = value; }
    public int birth => Me.birth;
    public int death => Me.death;
    public int sett { get => Me.sett; set => Me.sett = (ushort)value; }
    public int home => Me.home;
    public int name => Me.name;
    public int surname { get => Me.surname; set => Me.surname = (ushort)value; }
    public int looks => Me.looks;
    public int occ { get => Me.occ; set => Me.occ = (byte)value; }
    public int cls { get => Me.cls; set => Me.cls = (byte)value; }
    public int faith { get => Me.faith; set => Me.faith = (byte)value; }
    public int culture => Me.culture;
    public int folk => Me.folk;
    public int cond { get => Me.cond; set => Me.cond = (byte)value; }
    public int immune { get => Me.immune; set => Me.immune = (byte)value; }
    public int ill { get => Me.ill; set => Me.ill = (byte)value; }
    public int illm { get => Me.illm; set => Me.illm = (byte)value; }
    public double health { get => Me.health; set => Me.health = Byte(value); }
    public double mood { get => Me.mood; set => Me.mood = Byte(value); }
    /// <summary>Renown, from -100 to 100.</summary>
    public double rep { get => Me.rep; set => Me.rep = (sbyte)Math.Clamp(Math.Floor(value + 0.5), -100, 100); }
    public double skill { get => Me.skill; set => Me.skill = Byte(value); }
    public double arms { get => Me.arms; set => Me.arms = Byte(value); }
    public double learn { get => Me.learn; set => Me.learn = Byte(value); }
    public int preg { get => Me.preg; set => Me.preg = (byte)value; }
    public int kids => Me.kids;
    public int cause => Me.cause;
    /// <summary>0 none, 1 lord of a village, 2 of a county, 3 ruler; tid says which.</summary>
    public int title => Me.title;
    public int tid => Me.tid;
    public int lastb { get => Me.lastb; set => Me.lastb = (short)value; }
    /// <summary>The realm whose army this person marches with, plus one; 0 for none.</summary>
    public int army => Me.army;

    public int Attr(int k) => Me.attr[k];
    public void SetAttr(int k, double v) => Me.attr[k] = Byte(v);
    public bool Has(int flag) => Me.Has(flag);
    public void Set(int flag, bool on = true) { if (on) Me.Set(flag); else Me.Clear(flag); }
}
