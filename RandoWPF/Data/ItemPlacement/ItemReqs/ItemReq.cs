using Bartz24.Data;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Bartz24.RandoWPF;

public abstract class ItemReq
{
    public static readonly BoolItemReq TRUE = new(true);
    public static readonly BoolItemReq FALSE = new(false);

    private static Dictionary<string, IItem> itemsCache = null;
    private static Dictionary<string, ItemLocation> itemLocationsCache = null;

    public static Func<Dictionary<string, IItem>> ItemProvider { private get; set; }
    public static Func<Dictionary<string, ItemLocation>> ItemLocationProvider { private get; set; }

    public static void ClearItemCache()
    {
        itemsCache = null;
    }

    public static Dictionary<string, IItem> GetItems()
    {
        if (itemsCache == null)
        {
            itemsCache = ItemProvider();
        }
        return itemsCache;
    }

    public static Dictionary<string, ItemLocation> GetItemLocations()
    {
        if (itemLocationsCache == null)
        {
            itemLocationsCache = ItemLocationProvider();
        }
        return itemLocationsCache;
    }

    public bool IsValid(ProgressionState state)
    {
        if (ValidationStack.Count > 100)
        {
            throw new RandoException("Item requirement validation stack overflow", "Item requirement validation stack overflow");
        }

        // Return false if this has already been checked
        if (ValidationStack.Any(s => s == this))
        {
            return false;
        }

        ValidationStack.Push(this);
        bool valid = IsMet(state);
        ValidationStack.Pop();

        return valid;
    }
    protected virtual bool IsMet(ProgressionState state) { return true; }

    public virtual bool HasUpperBound()
    {
        return false;
    }

    public List<string> GetPossibleRequirements()
    {
        if (ValidationStack.Count > 100)
        {
            throw new RandoException("Item requirement possible stack overflow", "Item requirement possible stack overflow");
        }

        // Return empty list if this has already been checked
        if (PossibleStack.Any(s => s == this))
        {
            return new List<string>();
        }

        PossibleStack.Push(this);
        List<string> possible = GetPossibleRequirementsImpl();
        PossibleStack.Pop();

        return possible;
    }

    protected virtual List<string> GetPossibleRequirementsImpl() { return new List<string>(); }
    public virtual int GetPossibleRequirementsCount() { return 0; }

    protected int BaseDifficulty { get; set; } = 0;

    public virtual int GetDifficulty(ProgressionState state)
    {
        return IsValid(state) ? BaseDifficulty : -1;
    }

    public static Stack<ItemReq> ValidationStack { get; set; } = new();
    public static Stack<ItemReq> PossibleStack { get; set; } = new();

    static ItemReq()
    {
        parseMapping.Add("AND", args => And(args.Select(s => Parse(s)).ToArray()));
        parseMapping.Add("OR", args => Or(args.Select(s => Parse(s)).ToArray()));
        parseMapping.Add("I", args => args.Count > 1 ? Item(args[0], int.Parse(args[1])) : Item(args[0], 1));
        parseMapping.Add("M", args => args.Count > 1 ? Max(args[0], int.Parse(args[1])) : Max(args[0], 1));
        parseMapping.Add("C", args => args.Count > 1 ? Category(args[0], int.Parse(args[1])) : Category(args[0], 1));
        parseMapping.Add("SELECT", args => Select(int.Parse(args[0]), args.Skip(1).Select(s => Parse(s)).ToArray()));
        parseMapping.Add("A", args => Area(args[0]));
        parseMapping.Add("L", args => args.Count > 1 ? Location(args[0], int.Parse(args[1])) : Location(args[0], 1));
        parseMapping.Add("T", args => args.Count > 1 ? Trait(args[0], int.Parse(args[1])) : Trait(args[0], 1));
        parseMapping.Add("F", args => args.Count > 1 ? Flag(args[0], bool.Parse(args[1])) : Flag(args[0], true));
    }

    public static ItemReq Item(string item, int amount = 1)
    {
        return new AmountItemReq(item, amount);
    }
    public static ItemReq Max(string item, int amount = 1)
    {
        return new MaxAmountItemReq(item, amount);
    }
    public static ItemReq Category(string category, int amount = 1)
    {
        return new CategoryAmountItemReq(category, amount);
    }
    public static ItemReq And(params string[] items)
    {
        return And(items.Select(i => Item(i)).ToArray());
    }
    public static ItemReq And(params ItemReq[] reqs)
    {
        return new AndItemReq(reqs.ToList());
    }
    public static ItemReq Or(params string[] items)
    {
        return Or(items.Select(i => Item(i)).ToArray());
    }
    public static ItemReq Or(params ItemReq[] reqs)
    {
        return new OrItemReq(reqs.ToList());
    }
    public static ItemReq Select(int count, params ItemReq[] reqs)
    {
        return new SelectItemReq(count, reqs.ToList());
    }
    public static ItemReq Area(string areaName)
    {
        return new AreaItemReq(areaName);
    }
    public static ItemReq Location(string trait, int amount = 1)
    {
        return new LocationTraitsItemReq(trait, amount);
    }

    public static ItemReq Trait(string trait, int amount = 1)
    {
        return new TraitAmountItemReq(trait, amount);
    }

    public static ItemReq Flag(string flag, bool enabled = true)
    {
        return new FlagItemReq(flag, enabled);
    }

    private static Dictionary<string, Func<List<string>, ItemReq>> parseMapping = new();

    public static void RegisterMapping(string name, Func<List<string>, ItemReq> func)
    {
        parseMapping.Add(name, func);
    }

    public static ItemReq Parse(string s)
    {
        if (string.IsNullOrEmpty(s))
        {
            return TRUE;
        }

        if (s.Count(c => c == '(') != s.Count(c => c == ')'))
        {
            throw new RandoException("Item Requirement parsed has invalid parentheses syntax: " + s, "Invalid requirement");
        }

        string name = s.Substring(0, s.IndexOf("("));
        string argString = s.Substring(s.IndexOf("(") + 1, s.FindClosingBracketIndex('(', ')') - s.IndexOf("(") - 1);
        if (s.Substring(s.FindClosingBracketIndex('(', ')') + 1).StartsWith("|"))
        {
            throw new Exception("Unexpected ItemReq at the same level in: " + s);
        }

        List<string> args = new();
        int depth = 0;
        int argumentStart = 0;
        for (int index = 0; index < argString.Length; index++)
        {
            if (argString[index] == '(')
            {
                depth++;
            }
            else if (argString[index] == ')')
            {
                depth--;
            }
            else if (argString[index] == '|' && depth == 0)
            {
                args.Add(argString[argumentStart..index]);
                argumentStart = index + 1;
            }
        }

        args.Add(argString[argumentStart..]);
        if (parseMapping.ContainsKey(name))
        {
            ItemReq req = parseMapping[name](args);
            string end = s.Contains(")") ? s.Substring(s.LastIndexOf(")") + 1) : s;
            if (end.Contains("^"))
            {
                req.BaseDifficulty = int.Parse(end.Substring(end.IndexOf("^") + 1));
            }

            return req;
        }
        else
        {
            throw new RandoException("Item Requirement parsed is not supported: " + s, "Invalid Item requirement");
        }
    }

    public string GetDisplay()
    {
        return GetDisplay(s => s);
    }

    public virtual string GetDisplay(Func<string, string> itemNameFunc)
    {
        return "None";
    }

    public override string ToString()
    {
        return GetDisplay();
    }

    public override bool Equals(object obj)
    {
        // Needs to be overridden 
        throw new NotImplementedException();
    }

    public override int GetHashCode()
    {
        // Needs to be overridden 
        throw new NotImplementedException();
    }

    public static bool operator ==(ItemReq a, ItemReq b)
    {
        if (a is null && b is null)
        {
            return true;
        }

        if (a is null || b is null)
        {
            return false;
        }

        return a.Equals(b);
    }

    public static bool operator !=(ItemReq a, ItemReq b)
    {
        return !(a == b);
    }

    public static string EscapePythonString(string value)
    {
        return value.Replace("\\", "\\\\").Replace("\"", "\\\"");
    }

    public abstract string GetArchipelagoRule(Func<string, string> itemNameFunc);
    public virtual IEnumerable<string> GetArchipelagoPreamble(string gameName) => Enumerable.Empty<string>();

    /// <summary>
    /// Get all sub-requirements of type T
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <returns></returns>
    public abstract List<T> GetOf<T>() where T : ItemReq;
}
