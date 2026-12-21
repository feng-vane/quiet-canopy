using System.Collections.Generic;

namespace Atelier.V2
{
    // Editorial text for the Quiet Canopy collection. References and price variants
    // are recorded in StreamingAssets/GalleryReferences/Exhibit-sources.md.
    internal static class ExhibitNotes
    {
        internal sealed class Botany
        {
            public readonly string habitat, cycle, propagation;
            public Botany(string habitat,string cycle,string propagation)
            {this.habitat=habitat;this.cycle=cycle;this.propagation=propagation;}
        }

        internal static readonly Dictionary<string,Botany> Plants=new Dictionary<string,Botany>
        {
            {"P01",new Botany("The spirals are stems. This rush thrives at pond margins where its roots stay wet.","A clump returns year after year, spreading by short underground stems. Small brown flowers appear in summer.","Divide the clump in spring. Each division needs both roots and shoots.")},
            {"P02",new Botany("Fuzzy leaves form a low rosette. Bright, filtered light suits this tropical African woodland plant.","An evergreen perennial, it can flower repeatedly indoors when light and warmth are steady.","Root a healthy leaf with its stalk in a light, moist mix. Tiny rosettes form at the base.")},
            {"P03",new Botany("Long, arching leaves catch filtered light. Thick roots store water through brief dry spells.","This perennial sends out long stalks with small white flowers and, later, miniature rosettes.","Pin a plantlet onto damp potting mix. Cut its runner after the new roots take hold.")},
            {"P04",new Botany("A tropical American climber, it uses aerial roots to cling to tree trunks.","Young leaves have solid blades. As a well-lit vine climbs, new leaves develop holes and deep splits.","Root a stem cutting that includes a node. A detached leaf alone cannot make a new vine.")},
            {"P05",new Botany("This West African tree has broad, leathery leaves with prominent veins. Indoors it needs a bright position.","A woody evergreen, it adds new leaves at shoot tips and can eventually outgrow a room.","Root a stem-tip cutting with a node. A single leaf cannot develop into a branching tree.")},
            {"P06",new Botany("Thick, upright leaves store water. Let a free-draining mix dry between waterings.","An evergreen succulent, it sends up new leaf fans from creeping underground stems.","Divide a rooted fan to keep its yellow margins. Leaf cuttings may produce all-green plants.")},
            {"P07",new Botany("Peace lilies grow on shaded tropical forest floors. Their broad leaves prefer even moisture.","These clumping perennials flower more freely in bright, filtered light. The white hood is a modified leaf; the tiny flowers crowd the central spike.","Separate a rooted crown from a mature clump and pot it at the same depth.")},
            {"P08",new Botany("Native to tropical Asian forests, Chinese evergreens grow in warmth and filtered light.","This slow-growing perennial forms leafy canes. A pale spathe surrounds the compact flower spike.","Divide an established clump or root a short stem cutting with a node.")},
            {"P09",new Botany("This South African perennial forms fans of paddle-shaped leaves. A bright, sunny spot favours flowering.","Seedlings take years to reach flowering size. Mature clumps lift orange and blue flowers above their leaves.","Divide a rooted fan from a mature clump. Seed propagation is possible but slower.")},
            {"P10",new Botany("A Madagascan palm with arching, feather-like fronds, it grows best in bright, filtered light.","New canes rise beside the older stems. Each frond emerges as a folded spear before its leaflets open.","Grow from seed or separate a basal shoot that already has roots of its own.")},
            {"P11",new Botany("Fine leaflets line arching fronds. Humid air and evenly moist soil suit this fern.","New fronds unroll from coils. Mature fronds carry spore clusters underneath; ferns have no flowers.","Divide the root ball or pot up a young plant that has rooted along a runner.")},
            {"P12",new Botany("English lavender is a woody Mediterranean shrub. Sun and freely draining soil keep its fine foliage healthy.","Flowering spikes rise in summer above last year's woody framework. The foliage is aromatic year-round in mild climates.","Root non-flowering shoot cuttings to preserve the traits of a particular cultivar.")},
            {"P13",new Botany("A succulent from Mexico, golden sedum stores water in fleshy leaves and favours freely draining soil.","An evergreen perennial, it makes branching rosettes. Small white flowers appear in clusters in spring.","Take soft stem cuttings in early summer and root them in a gritty mix.")}
        };

        internal sealed class ObjectNote
        {
            public readonly string text, comparison;
            public ObjectNote(string text,string comparison=""){this.text=text;this.comparison=comparison;}
        }

        internal static readonly Dictionary<string,ObjectNote> Objects=new Dictionary<string,ObjectNote>
        {
            {"F01",new ObjectNote("The oak back curves into the arms. Its continuous line frames the linen cushion and leaves the grain visible around the sitter.","ferm LIVING · Herman oak lounge chair · $2,579")},
            {"F02",new ObjectNote("Travertine is a porous limestone. The pale circular top shows its quiet variation in tone; three splayed oak legs leave it open underneath.","ferm LIVING · Travertine Table, large · $1,229")},
            {"F03",new ObjectNote("The planters give the bench its two ends. Ceramic separates damp soil from the oak seat and brings foliage close to a seated visitor.")},
            {"F04",new ObjectNote("An array of oak slats wraps two ceramic troughs. Turning the slats changes how much foliage can be seen through the screen.")},
            {"F05",new ObjectNote("Linen softens the outline of the light source. A narrow metal stem and a weighty stone foot balance the wide shade.","ferm LIVING · Arum Arched floor lamp · $2,185")},
            {"F06",new ObjectNote("Unglazed clay allows moisture to evaporate through the pot wall. The thickened rim gives the tapered vessel a firm edge to lift.","ferm LIVING · Mus plant pot, large · $49")},
            {"F07",new ObjectNote("Low oak arms expose the edge of the woven upholstery. The two-seat span suits a conversation without closing off the view across the room.","ferm LIVING · Rico two-seat sofa, Nordic Bouclé · $5,359")},
            {"F08",new ObjectNote("A long timber top brings the grain of oak and walnut into view. Rounded corners ease the passage around the end seats.","ferm LIVING · Atura dining table, oak top · $3,175")},
            {"F09",new ObjectNote("Metal trestles keep the space below the oak top open. The slim drawer puts stationery within reach without a stack of side cabinets.","ferm LIVING · Feve desk in ash · $1,885")},
            {"F10",new ObjectNote("The curved timber back follows the sitter's shoulders. Its dark metal support reads as a thin line beneath the much wider wooden seat.","ferm LIVING · Boda armchair in beech · $585")},
            {"F11",new ObjectNote("Open-backed shelves allow the wall to show through. Changing the height of the books changes the pattern of light and shadow.","ferm LIVING · Kona bookcase, 2 × 4 · $1,985")},
            {"F12",new ObjectNote("A pale stone surface sits above three walnut doors. The long, low proportions provide display space below eye level.","ferm LIVING · Scarni ash sideboard · $2,779")},
            {"F13",new ObjectNote("A low oak platform outlines the mattress. The broad headboard gives the bed a horizontal emphasis against the wall.","ferm LIVING · Kona oak daybed frame · $2,185")},
            {"F14",new ObjectNote("A slim dark bezel frames a glass display. Concealing the wall bracket lets the screen read as a single flat rectangle.","Roku · Select Series 55-inch QLED TV · $349.99")},
            {"H01",new ObjectNote("Books occupy the rigid horizontal shelves while foliage trails between them. Separate ceramic pots keep damp soil away from the books.")},
            {"H02",new ObjectNote("The planter acts as the base of a reading lamp. The fabric shade casts a soft pool of light while the leaves break its outline.")},
            {"A01",new ObjectNote("The oak shelf widens where a pot rests and narrows at its tip. A dark bracket below makes the support legible against the wall.","ferm LIVING · Lager small single wall shelf · $115")},
            {"A02",new ObjectNote("The fan-shaped ginkgo leaf reads clearly against pale paper. A narrow walnut frame keeps the eye on the silhouette.","Frame only: Umbra · Prisma picture frame · $17.50")},
            {"A03",new ObjectNote("The repeated leaflets give the fern study its rhythm. A slim walnut frame encloses the delicate drawing without a heavy border.","Frame only: Umbra · Prisma picture frame · $17.50")},
            {"A04",new ObjectNote("Brass clips hold the botanical sheets against a horizontal oak rail. The papers can be changed without reframing the display.","ferm LIVING · Leta picture rail · $115")},
            {"A05",new ObjectNote("The low weave gives chairs a level surface. Linen binding protects the perimeter, where foot traffic first wears the fabric.","ferm LIVING · Forma wool rug, small · $555")},
            {"X01",new ObjectNote("A climber finishes the screen. Walnut uprights and fine wires set out the grid; overlapping clematis leaves gradually soften it. Open gaps keep a view through the foliage.")},
            {"X02",new ObjectNote("Two canopies share a silhouette: the broad lampshade and the fan-shaped ginkgo leaves beneath it. A low stone planter anchors the slender stem. The leaves interrupt the light, casting moving shadows.")},
            {"X03",new ObjectNote("A planted seam divides stone from oak. The ferns sit just below the tabletop, keeping their leaves in view and both sides clear for cups.")},
            {"X04",new ObjectNote("The basin and the narrow planting bed trace the same edge. Stone marks the wet working surface; foliage gathers along its margin, recalling the vegetation beside a stream.")}
        };
    }
}

