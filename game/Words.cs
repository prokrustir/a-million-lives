namespace Lives.Play;

/// <summary>Names and words for everything the engine keeps as numbers.</summary>
public static class Words
{
    /// <summary>A people: the folk it belongs to, where it lives, given names, and the pieces that family and place names are made of.</summary>
    public sealed record Culture(string Name, int Folk, string Home, string[] Men, string[] Women, string[] FamilyA, string[] FamilyB, string[] PlaceA, string[] PlaceB);
    static string[] L(string s) => s.Split(' ');

    public static readonly Culture[] CULTURES =
    {
        new("Hrafnar", 0, "the cold northern coasts",
            L("Arnvid Bjarni Eirik Finnr Geir Hakon Ivar Jorund Kettil Leif Magni Njal Orm Ragnvald Sigurd Toke Ulf Vagn Yngvar Asmund Brand Dag Egil Frodi Grim Hallvard Skuli Snorri Styrbjorn Torvald Hrolf Audun"),
            L("Aslaug Bera Dagny Eydis Frida Gudrun Hild Inga Jorunn Katla Lagertha Marit Nanna Oddny Ragna Sigrid Thora Unn Vigdis Yrsa Astrid Bergljot Disa Embla Gunnhild Helga Idunn Ragnhild Solveig Torunn Tove Svala"),
            L("Raven Stone Wolf Oar Frost Iron Whale Red Long Ash Storm Bear Salt Elk Hawk Bone Skald Sword North Gull Birch Seal Thunder Wave Boar"),
            L("son brow hand beard shield keel strand foot cloak bane holt"),
            L("Raven Kald Skar Thorn Hval Isen Nord Stor Grim Bjarn Vind Selj Hrim Fisk Tund Svart"),
            L("vik fjord heim ness by havn dal strand holm gard sund fell")),
        new("Velichi", 0, "the forest rivers of the east",
            L("Bogdan Boris Dobromir Gleb Igor Jaromir Kazimir Lubomir Mstislav Oleg Radovan Rostislav Slavomir Stanimir Svyat Tomislav Vadim Vlad Vsevolod Yaropolk Zdenek Zoran Milan Miron Dragan Ratibor Pribek Lech Mieszko Boleslav Damir Volkan"),
            L("Bogna Bozena Dobrava Danica Halina Jasna Kalina Ludmila Milena Mirka Nadezda Olga Predslava Radka Slavena Snezana Svetla Tatyana Vera Vesna Yarina Zlata Zora Zofia Draga Lada Malina Rusana Rada Stanka Vanda Wera"),
            L("Vol Med Bor Lip Zel Kov Ryb Gor Dub Sok Bel Cher Mor Vod Zim Zol Tver Krasn Star Nov Yar Pol Lug Bob Kop"),
            L("kov ovich ensky inov ak ets anov orenko nik itsa ar"),
            L("Novo Belo Zelen Dubro Vyso Kras Med Lipo Staro Yaro Volko Gorno Cherno Tveri Brezo Zlato"),
            L("grad slav vets polye mir gorsk brod vka nitsa dvor hrad ves")),
        new("Aldmark", 0, "the central lowlands",
            L("Adalbert Anselm Berthold Conrad Dietrich Eberhard Friedrich Gerhard Gottfried Hartmann Heinrich Hugo Konrad Lambert Leopold Ludolf Manfred Otto Rainald Reinhard Rudolf Siegfried Ulrich Volkmar Walther Werner Wilhelm Wolfram Burkhard Emmerich Gunther Klaus"),
            L("Adelheid Agnes Bertha Brunhild Clothilde Dorothea Edeltraud Elsbeth Gerda Gertrud Gisela Hedwig Heilwig Hildegard Irmgard Judith Kunigunde Liutgard Margarethe Mathilde Mechthild Oda Ottilie Richardis Roswitha Sieglinde Sophie Theophanu Ursula Uta Walburga Wiltrud"),
            L("Acker Berg Birken Eisen Falken Garten Hoch Holz Kessel Klein Korn Lange Linden Mühl Ober Reb Roth Schön Silber Stein Unter Wald Weiss Winter Zimmer"),
            L("mann bauer müller hauer bach feld stein berg hardt meier hofer"),
            L("Alten Brücken Eber Falken Grün Hohen König Linden Mühl Neu Ost Rosen Schwarz Stein Wolfs Weiss"),
            L("burg dorf feld hausen stadt furt bach heim berg brück au wald")),
        new("Cairnech", 0, "the wet western hills",
            L("Aidan Aengus Brannoc Brendan Cadoc Callan Cathal Cian Conall Cormac Declan Diarmad Eoghan Fergus Fintan Gareth Gwyn Idris Kieran Lorcan Madoc Murdoch Niall Oisin Owain Rhys Ronan Ruadh Tadhg Talan Torin Tristan"),
            L("Aine Aisling Arianwen Brenna Brigid Bronwyn Caitrin Ceridwen Deirdre Eithne Elen Enid Fiona Gwenllian Iona Isolde Kerensa Mairead Maeve Morgana Morwenna Niamh Nerys Nuala Olwen Orla Rhian Roisin Rowena Saoirse Sorcha Una"),
            L("Bran Cael Con Dun Fin Glen Kil Lor Mac Mor Nev Pen Pol Rhos Tal Tre Car Dar Gal Lan Mal Os Rav Tor Whel"),
            L("more nan ley agh owen arty iock wyn eth ard ane"),
            L("Aber Bally Caer Dun Glen Inver Kil Llan Pen Strath Tre Cul Ard Loch Ros Car"),
            L("more garth dovan carrick nevis laren wyth mawr dara kerry tyn ennis")),
        new("Montrevin", 0, "the vineyards and tilting fields of the heartland",
            L("Alaric Amaury Arnaud Aubert Baudouin Bertrand Charles Clovis Enguerrand Etienne Foulques Gaston Gautier Geoffroi Gilles Guillaume Guy Henri Hugues Jehan Lancelin Louis Olivier Perrin Philippe Raoul Renaud Robert Roland Thibault Tancred Yves"),
            L("Adele Aelis Agathe Alix Amice Beatrix Blanche Catherine Clemence Eleonore Emeline Ermengarde Genevieve Heloise Isabeau Jehanne Laure Mahaut Marguerite Marie Melisende Odette Perronelle Philippa Rosamonde Sibylle Solange Yolande Yvette Ysabel Oriane Petronille"),
            L("Beau Bois Brun Char Clair Cour Dela Four Grand Haute Lam Mar Mont Per Petit Pont Roch Rous Sauv Val Ville Fon Gar Berg Dub"),
            L("bert chant court din eau ville ier mont rac nel in"),
            L("Beau Bel Château Clair Fontaine Mont Pont Roche Saint- Val Ville Haute Vigne Chante Aigue Neuf"),
            L("mont lieu fort vaux ville rive aubin lac court briand marais champ")),
        new("Serravi", 0, "the banking and trading cities of the south",
            L("Alessio Angelo Baldassare Bartolo Benozzo Carlo Cesare Cosimo Dante Domenico Enzo Fabrizio Federigo Filippo Galeazzo Giacomo Giovanni Guido Jacopo Lapo Leonello Lorenzo Marco Matteo Niccolo Orsino Paolo Piero Rinaldo Sandro Tommaso Vieri"),
            L("Alba Angelica Bianca Bona Camilla Caterina Chiara Contessa Diamante Elena Fiammetta Francesca Ginevra Giovanna Ippolita Isabetta Laura Lucia Lucrezia Maddalena Marietta Nannina Oretta Piccarda Rosa Selvaggia Simona Tessa Tita Vanna Violante Zita"),
            L("Alber Bar Bel Bon Can Cap Cas Fer Gal Lan Mal Med Mor Pan Per Rin Ros Sal Sfor Spin Stro Tor Val Vis Zan"),
            L("ini etti ucci elli ardi oni ico acci ola ari esi"),
            ["Monte", "Porto", "Castel", "Santa ", "Civita", "Acqua", "Fiore", "Terra", "Campo", "Rocca", "Bella", "Mira", "Serra", "Villa", "Ponte", "Vento"],
            L("nera chiara vecchia longo fiore alta bianca verde marina reale sole franca")),
        new("Kallithean", 0, "the old empire of the southern sea",
            L("Alexios Andronikos Bardas Basil Demetrios Euthymios Isidoros Herakleios Isaakios Konstans Leontios Manouel Markianos Michael Nikephoros Niketas Petronas Philotheos Phokas Romanos Sergios Stauros Stephanos Symeon Theodoros Theophilos Thomas Tiberios Tzimis Zenon Justinos Kosmas"),
            L("Agathe Aikaterine Anna Eirene Eudokia Euphemia Euphrosyne Helena Ioanna Kale Kassia Komnene Makrina Maria Melania Pelagia Pulcheria Simonis Sophia Styliane Thekla Theodora Theophano Theodote Verina Xanthe Xene Zenobia Zoe Olympias Phaidra Ariadne"),
            L("Arg Bou Dal Dio Dou Gab Kam Kan Kom Kour Lask Lek Mal Mel Pal Phil Phok Rhang Skler Tar Tor Vat Vry Xiph Zig"),
            L("atzes ides enos opoulos as aris ites on eles akis oros"),
            L("Kalli Neo Heli Theo Leuko Anti Philo Niko Chryso Amphi Meso Pyr Thalas Argo Euro Hiero"),
            L("polis nesos thea kastron limni kome porta dromos petra phalia mene arion")),
        new("Castrel", 0, "the dry highlands of sheep and fortresses",
            L("Alfonso Alvaro Beltran Bermudo Diego Enrique Fadrique Fernan Fortun Garcia Gaspar Gonzalo Gutierre Iñigo Jaime Jimeno Juan Lope Martin Mendo Nuño Ordoño Pedro Pelayo Ramiro Ramon Rodrigo Sancho Suero Tello Velasco Vicente"),
            L("Aldonza Beatriz Berenguela Blanca Catalina Constanza Dulce Elvira Estefania Eva Fronilde Gontrodo Ines Isabel Jimena Juana Leonor Luisa Mafalda Mayor Mencia Oneca Pilar Raquel Sancha Sol Teresa Toda Urraca Violante Ximena Zaida"),
            L("Agui Alcar Bara Bena Cabre Car Cas Cor Dela Espi Fer Gal Guz Her Lar Mal Men Mon Nav Oli Pal Que Rio Sal Vil"),
            L("az illa ero ar ada ena osa ales era al on"),
            L("Alba Torre Villa Peña Castro Fuente Cala Monte Guada Alca Medina Val Sierra Puente Campo Rio"),
            L("rey mora lobos rubia seca cana zar dueñas hermosa frio grande tilla")),
        new("Qasirah", 0, "the deserts, oases and caravan cities",
            L("Abbas Anwar Bakr Dawud Faris Farid Ghazi Hakim Hamza Harun Hasan Idris Ismail Jafar Jamil Karim Khalil Malik Mansur Munir Nasir Qasim Rashid Salim Sinan Tariq Umar Walid Yahya Yusuf Zafar Ziyad"),
            L("Aisha Amina Asma Badra Dalal Farida Fatin Ghada Habiba Halima Hind Jamila Khadija Layla Lubna Maha Maryam Munira Nadira Najma Noor Qamar Rabia Safiya Salma Samira Shirin Sumaya Thuraya Yasmin Zahra Zaynab"),
            L("al-Ba al-Dar al-Fa al-Ha al-Ja al-Kha al-Ma al-Na al-Qa al-Ra al-Sa al-Sha al-Ta al-Wa al-Za ibn-Ha ibn-Ra ibn-Sa ibn-Ta ibn-Za ibn-Mu ibn-Ja ibn-Ka ibn-Na ibn-Qa"),
            L("rid zin mir shim lawi thir ffar bbas nani dir qub"),
            ["Qasr ", "Bab ", "Wadi ", "Ain ", "Dar ", "Bir ", "Tel ", "Madinat ", "Ras ", "Jebel ", "Suq ", "Hisn "],
            L("al-Nur Zahir Sahra Jadid Amar Safa Rahim Malik Qadim al-Shams Nakhla Marjan Faris al-Hajar Rumman Azraq")),
        new("Tumen", 0, "the open steppe",
            L("Alagh Altan Arslan Batu Bayan Berke Bilge Boroldai Chagatai Dogan Esen Ganbold Ilter Jochi Kadan Kerei Kutlu Mongke Nogai Ogtai Orda Qutuz Sartaq Subutai Temur Toghrul Tolun Toqta Ulagan Yesun Yolbars Chono"),
            L("Aibike Altani Ayasha Borte Chabi Checheg Erdeni Ghoa Gulchin Hoelun Ibakha Khulan Kutulun Mandukhai Nomin Oghul Oyun Qadagan Sarangerel Saran Sochigel Sorkhokhtani Tegus Temulun Todogen Tomris Toregene Tsetseg Yesugen Yesui Ayla Umay"),
            L("Altan Aq Bor Buq Chagh Dal Ir Kara Ker Khon Kok Mang Mer Nai Ong Qon Sal Sul Tat Teg Tog Ulan Un Yar Zal"),
            L("jin tai gut gir dai kan bai lar chi sun gul"),
            L("Kara Ulan Altan Kok Aq Tegri Bor Sary Temir Boz Kyzyl Orda"),
            L("kum balik tash su orda tobe dala gol bulak kent yurt saray uul kechi")),
        new("Imbasa", 0, "the hot river country of the far south",
            L("Abeku Adeyemi Akin Ayo Baako Bakari Chike Chidi Dembe Diallo Ekon Enzi Faraji Gyasi Idowu Issa Jabari Kato Kofi Kwame Mamadu Mansa Modibo Nnamdi Obi Oluwa Sekou Simba Sundiata Tariku Uzoma Zuberi"),
            L("Abena Adaeze Adia Amara Asha Ayana Bintou Chioma Dalila Efua Eshe Fatou Folami Habika Ife Imani Isoke Kamaria Kessie Lindiwe Makena Nala Ngozi Nia Oni Penda Sade Safia Sanaa Thandi Yaa Zuri"),
            L("Ade Afo Aki Ama Ban Che Dia Eke Ga Igw Jab Ka Kon Ma Mbe Nda Nko Oba Oko Ola Sa To Uma Wa Zu"),
            L("lade nte yemi bari lo kwe mbo ra tunde re sana"),
            L("Mba Kano Oru Zim Ndo Bama Kili Ama Tomba Sene Wala Ife Gao Luba Djen Osho"),
            L("bawe ra ko gala ndi wa nza bo ria mani kuru ta")),
        new("Khazgrim", 1, "the high mountain halls",
            L("Balgrim Barund Borin Dagnar Dolgrun Durgan Falgrim Farin Forgrim Gorim Gromli Harbek Hargrim Kazrik Kildrak Korgan Morgran Norgrim Okri Orsik Ragnok Rurik Skalf Skorri Storn Thorgrim Thrain Traubon Ulfgar Valgrim Veit Zadrik"),
            L("Amberra Artin Audhild Bardryn Brunna Dagra Dagnal Eldeth Falkrunn Gerdis Gunnloda Gurdis Hlin Ilde Kathra Kristryd Liftrasa Mardred Morva Nurra Riswynn Runa Sannl Thordra Thyra Torbera Torgga Valka Vistra Hilda Oda Brynja"),
            L("Anvil Black Boulder Bronze Coal Copper Deep Ember Fire Flint Forge Gold Granite Hammer Iron Mithril Oath Rock Rune Silver Slate Steel Stone Under Vault"),
            L("beard hand helm heart fist delver breaker brow shield mantle hold"),
            ["Khaz", "Barak ", "Dol", "Grim", "Karak ", "Thrun", "Zagar", "Gund", "Bael ", "Kor", "Dur", "Azan"],
            L("modr dum gath heim gar azul grund zar karn thol rak bar morn kadrin")),
        new("Durnholt", 1, "the mining towns of the lower hills",
            L("Alrik Bofri Brokk Dwalgar Eitri Fundin Galar Gimrod Hanar Ivaldi Jari Kili Lofar Motsog Nabbi Nordri Onar Regin Sindri Sudri Tekk Thekk Thror Uni Vali Vestri Vitri Yngling Bombor Dori Nori Austri"),
            L("Alfrun Birla Dis Dorrun Embra Frera Gara Grenda Hanna Helja Isolf Jarna Kelda Lofn Magna Nisse Olga Ragni Runhild Sif Signy Skadi Snotra Svana Tyrra Ulla Vaya Vildra Yggrun Zanna Marta Berra"),
            L("Ale Barrel Bell Brass Brew Candle Clay Cog Dust Gate Hill Kettle Lantern Lead Mason Mole Pick Pit Quarry Salt Seam Shaft Tin Tunnel Wheel"),
            L("foot wright digger turner belly man keeper hand hauler boot cap"),
            L("Durn Holt Kupfer Stol Erz Gruben Hammer Unter Silber Schacht Tief Kohl"),
            L("holt gate delve hollow pit forge wold seam grove stead shaft barrow")),
        new("Sylvaren", 2, "the elder woods",
            L("Aelar Aerendil Althaea Aravel Caelum Celorin Daeron Elandor Elrohir Erevan Faelar Galinor Haldorin Ilphas Ithilor Laeroth Lorindel Maerion Naeris Oromis Paelias Quarion Riardon Saelihn Soveliss Thalion Theren Vaeril Varis Yaelith Zephyrel Caladhor"),
            L("Adrie Aerith Anaril Arwena Birel Caelynn Celebrin Drusilia Elanil Enna Faralda Galawen Ielenia Ilyana Keyleth Lia Lyriel Meriele Mialee Naivara Nimue Quelenna Sariel Shanairra Silaqui Sylvara Thia Tinuvel Vadania Valanthe Xanaphia Ysolel"),
            L("Amber Autumn Brook Dawn Dew Dream Dusk Evening Fern Hazel Leaf Lily Mist Moon Night River Shade Silver Song Star Summer Wild Willow Wind Winter"),
            L("whisper bough walker bloom weaver light wing fall song petal shade"),
            L("Syl Ael Lor Cael Thil Ith Quel Nim Elar Vael Mith Gala"),
            L("aren thalas ienne oriel indor uial wood rien andis ethil mere ossë")),
        new("Gorrakh", 3, "the ash wastes and broken steppe",
            L("Azgul Brughor Dargol Drokk Garmuk Ghazrag Gorbag Grishnar Grommak Hurgash Karguk Krull Lugdush Mogrul Morgash Muzgash Nargol Orgrim Radbug Rukhar Shagrat Skullgar Snagga Tharg Thokk Ugluk Urzog Varok Vrograk Yagul Zogrim Kurgan"),
            L("Arzha Baggi Dorgha Emen Engong Ghorza Grashna Gurzul Kansif Kharza Lagakh Mazoga Myev Neega Ovak Ownka Ragash Sharn Shautha Shel Sutha Tholla Ugor Ulumpha Urzoth Vola Volen Yevelda Yotha Zagra Bolar Murob"),
            L("Black Blood Bone Broken Burn Dark Dread Fang Fire Gore Grim Hide Iron Jaw Night One Red Rot Scar Skull Smoke Spear Split Thunder War"),
            L("tusk eater eye maw axe hide fist gut runner howl breaker"),
            L("Gor Ur Mog Drak Zhar Krul Bol Thrak Gash Naz Ruk Ogg"),
            L("gash nakh mar grom duur kesh thok rakh gul zug ghol oth")),
        new("Bramblefoot", 4, "the green hills of burrows and orchards",
            L("Alton Ander Bingo Bodo Cade Corrin Drogo Eldon Errich Falco Finnan Garret Hamfast Largo Lindal Lotho Lyle Merric Milo Mosco Osborn Perrin Pip Polo Reed Rollo Roscoe Samwin Tobold Wellby Wilcome Wendel"),
            L("Andry Bell Berylla Bree Callie Camellia Cora Daisy Diamanda Euphemia Esmeralda Jillian Kithri Lavinia Lidda Lily Lobelia Marigold Merla Myrtle Nedda Paela Pansy Pearl Portia Primula Rosie Seraphina Shaena Tansy Trym Vani"),
            L("Apple Barley Bramble Butter Cherry Clover Goose Good Green High Honey Hop Long Mill Mush Nettle Oat Plum Pudding Rose Sweet Tea Thistle Turnip Under"),
            L("bottom burrow foot hill bough leaf kettle worth cake barrel gather"),
            ["Apple", "Bramble", "Butter", "Clover", "Green", "Hay", "Honey", "Little ", "Mill", "Nether", "Thistle", "Under"],
            L("bury down wick hollow ford combe burrow dell ley stile field thorpe")),
    };

    /// <summary>Each faith and what its clergy are called.</summary>
    public static readonly string[][] FAITH =
    {
        ["the Old Hearth", "Hearthkeeper"],
        ["the Radiant Throne", "priest"],
        ["the Green Rite", "druid"],
        ["the Sevenfold Mystery", "hierophant"],
        ["the Path of the Lantern", "lampbearer"],
        ["the Endless Sky", "sky-seer"],
        ["the Ancestors' Table", "elder"],
        ["the Deep Forge", "forge-priest"],
        ["the Red Maw", "blood-speaker"],
        ["the Plain Word", "preacher"],
        ["the Burning Few", "zealot"],
        ["the Quiet Hand", "mender"],
    };
    /// <summary>The five folks.</summary>
    public static readonly string[] FOLK = ["Human", "Dwarf", "Elf", "Orc", "Halfling"];
    /// <summary>Ranks of society, lowest first.</summary>
    public static readonly string[] CLASS = ["Thrall", "Serf", "Freeholder", "Townsfolk", "Patrician", "Clergy", "Gentry", "Nobility"];
    /// <summary>Callings.</summary>
    public static readonly string[] OCC = [
        "child", "farmer", "herder", "fisher", "woodcutter", "miner", "hunter", "miller", "baker", "brewer", "smith", "carpenter", "mason", "weaver",
        "tailor", "tanner", "potter", "butcher", "merchant", "pedlar", "innkeeper", "sailor", "servant", "labourer", "soldier", "knight", "guard",
        "priest", "monk", "bishop", "scholar", "scribe", "physician", "midwife", "mage", "hedge witch", "minstrel", "thief", "beggar", "steward",
        "lord", "ruler", "courtier", "homemaker", "thrall worker", "jeweller", "armourer", "banker", "adventurer", "gravedigger", "executioner",
        "shipwright", "salt maker", "apothecary", "retired", "outlaw", "squire",
    ];
    public static readonly string[] GOODS = ["Grain", "Meat", "Fish", "Salt", "Timber", "Wool", "Iron", "Cloth", "Tools", "Weapons", "Ale and wine", "Luxuries"];
    public static readonly string[] ATTR = ["Strength", "Constitution", "Agility", "Intellect", "Charm", "Courage", "Piety", "Ambition", "Honesty", "Kindness", "Temper", "Diligence"];
    /// <summary>Illnesses.</summary>
    public static readonly string[] ILL = ["", "plague", "smallpox", "measles", "the bloody flux", "camp fever", "the sweat", "greywither", "marsh ague", "a festering wound", "fever"];
    /// <summary>What people die of.</summary>
    public static readonly string[] CAUSE = [
        "", "plague", "smallpox", "measles", "the bloody flux", "camp fever", "the sweat", "greywither", "marsh ague", "wounds", "fever", "old age",
        "infant weakness", "childbirth", "hunger", "battle", "the sack of their home", "murder", "an accident", "execution", "a beast",
        "consumption", "leprosy", "illness", "a duel", "a witch trial", "wild magic", "drowning", "grief", "a dark rite", "the wrath of heaven",
    ];
    /// <summary>Lasting conditions, one bit each.</summary>
    public static readonly string[] COND = ["maimed", "blind", "lame", "leprous", "consumptive", "barren", "troubled in mind", "pox-scarred"];
    /// <summary>Traits of character, one bit each.</summary>
    public static readonly string[] TRAIT = [
        "Brave", "Craven", "Kind", "Cruel", "Honest", "Deceitful", "Hard-working", "Idle", "Hot-headed", "Calm", "Ambitious", "Content", "Devout",
        "Doubting", "Charming", "Awkward", "Quick-witted", "Slow", "Lustful", "Chaste", "Greedy", "Generous", "Gregarious", "Solitary", "Gluttonous",
        "Temperate", "Vengeful", "Forgiving", "Curious", "Set in their ways", "Lucky", "Ill-starred",
    ];
    public static readonly string[] BIOME = [
        "deep sea", "coastal sea", "lake", "ice and tundra", "northern forest", "woodland", "plains", "steppe", "dry scrubland", "desert", "marsh",
        "hills", "mountains", "elder wood", "ash waste",
    ];
    public static readonly string[] KIND = ["hamlet", "village", "town", "city"];
    /// <summary>What a settlement lives from.</summary>
    public static readonly string[] SPEC = ["farming", "fishing", "mining", "forest", "pasture", "salt", "vineyard"];
    /// <summary>Buildings, one bit each.</summary>
    public static readonly string[] BUILD = ["church", "market", "school", "hospital", "castle", "port", "mine", "abbey", "cathedral", "wizards’ tower", "mill", "guildhall", "tourney ground"];
    public static readonly string[] GOV = ["Kingdom", "Elective Kingdom", "Republic", "Holy See", "Clanhold", "Empire"];
    /// <summary>Who follows a ruler.</summary>
    public static readonly string[] LAW = ["eldest son first", "eldest child first", "election by the great lords", "eldest man of the house", "eldest daughter first"];
    public static readonly string[] BEAST = ["", "dragon", "troll", "pack of ghouls", "dire wolves", "robber band", "host of the dead", "vampire"];
    public static readonly string[] WARCAUSE = ["border land", "the reclaiming of lost land", "faith", "rebellion", "the union of one people", "an old alliance", "a disputed crown"];
    public static readonly string[] HAIR = ["black", "dark brown", "brown", "chestnut", "auburn", "red", "fair", "white-blond"];
    public static readonly string[] EYES = ["brown", "dark", "hazel", "green", "grey", "blue", "pale blue", "amber"];
    /// <summary>Shades of skin.</summary>
    public static readonly string[] SKINS = ["very pale", "pale", "fair-skinned", "olive", "tawny", "brown-skinned", "dark brown", "black"];
    /// <summary>How heavy a person is.</summary>
    public static readonly string[] BUILDS = ["very slight", "thin", "lean", "average", "sturdy", "broad", "heavy", "huge"];
    public static readonly string[] HEIGHT = ["very short", "short", "shortish", "middling", "middling", "tall", "very tall", "towering"];
    /// <summary>The word before a noble house in each culture.</summary>
    public static readonly string[] PARTICLE = ["of", "of", "von", "of", "de", "di", "of", "de", "of", "of", "of", "of", "of", "of", "of", "of"];

    static readonly Dictionary<string, string> deaths = new()
    {
        ["battle"] = "fell in battle",
        ["execution"] = "was put to death",
        ["murder"] = "was murdered",
        ["a witch trial"] = "was burned as a witch",
        ["a duel"] = "was killed in a duel",
        ["drowning"] = "drowned",
        ["the sack of their home"] = "was killed when soldiers sacked their home",
        ["a beast"] = "was killed by a beast",
        ["wild magic"] = "was killed by wild magic",
        ["childbirth"] = "died in childbirth",
        ["an accident"] = "died in an accident",
        ["a dark rite"] = "was killed at a dark rite",
        ["the wrath of heaven"] = "was struck down by heaven",
    };
    /// <summary>How a death is told: "died of plague", "fell in battle".</summary>
    public static string DiedOf(int cause) => deaths.TryGetValue(CAUSE[cause], out var s) ? s : "died of " + CAUSE[cause];

    public static string Cap(string s) => s.Length == 0 ? s : char.ToUpper(s[0]) + s[1..];
    static uint Hash(uint x) => Engine.Util.Hash(x);
    /// <summary>No letter three times in a row where two pieces of a name meet.</summary>
    static string Smooth(string s) => System.Text.RegularExpressions.Regex.Replace(s, @"(.)\1\1", "$1$1");

    public static string Surname(int id)
    {
        if (id >= 50000)
        {
            int c = Math.Min(15, (id - 50000) / 180); var q = CULTURES[c]; uint h = Hash((uint)(id * 77 + 5));
            return PARTICLE[c] + " " + Cap(Smooth(q.PlaceA[h % q.PlaceA.Length] + q.PlaceB[(h >> 8) % q.PlaceB.Length]));
        }
        var u = CULTURES[Math.Min(15, id / 3000)]; int j = id % 3000 % (u.FamilyA.Length * u.FamilyB.Length);
        return Cap(u.FamilyA[j % u.FamilyA.Length] + u.FamilyB[j / u.FamilyA.Length]);
    }
    public static string Given(int name, int culture, bool female)
    {
        var l = female ? CULTURES[culture].Women : CULTURES[culture].Men;
        return l[name % l.Length];
    }
    static readonly string[] before = ["Upper ", "Lower ", "Old ", "New ", "East ", "West ", "North ", "South ", "Great ", "Long "];
    /// <summary>A name for each place, in the language of the people who live there, none used twice.</summary>
    public static string[] PlaceNames(IReadOnlyList<int> cultures, int seed, HashSet<string> used)
    {
        var names = new string[cultures.Count];
        for (int i = 0; i < names.Length; i++)
        {
            var q = CULTURES[cultures[i]];
            for (int t = 0; ; t++)
            {
                uint h = Hash((uint)(seed * 7919 + i * 31 + t * 104729));
                var n = Cap(Smooth(q.PlaceA[h % q.PlaceA.Length] + q.PlaceB[(h >> 8) % q.PlaceB.Length]));
                if (t > 12) n = before[(h >> 16) % 10] + n;
                if (used.Add(n) || t > 90) { names[i] = n; break; }
            }
        }
        return names;
    }
}
