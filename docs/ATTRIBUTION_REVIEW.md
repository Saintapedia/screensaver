# Attribution review

A pass over the Saintapedia quote packs to make attributions honest. It did three things:

1. **Relabelled** quotes whose usual attribution has no known source in the author's
   writings as `Attributed to …`, and corrected the author where the real one is known.
2. **Removed** quotes that were not by the named author at all and did not fit the pack,
   and second translations or paraphrases of a quote the pack already had.
3. **Added a `Source` column** and filled it in where the work is well known
   (e.g. `Confessions I.1`). The screensaver shows it after the author.

## Please check this before publishing

**These changes were made from general knowledge, not by looking each quote up in the
primary source.** Treat every entry below as a proposal:

- Section and paragraph numbers (e.g. `Diary 723`, `Against Heresies IV.20.7`) are the
  most likely thing to be off by an edition or numbering scheme. Verify them.
- "Attributed to" means "widely credited to this person, but no source was identified" —
  it is not a claim that the person never said it.
- Anything removed can be restored from git history.

Not reviewed: `scripture.csv` (verse references were taken as given) and the wording of
translations. Quotes with no entry below were left exactly as they were, which means
*unchecked*, not *verified* — many are traditional attributions that would also benefit
from a source. Modern paraphrases of ancient authors (several Marcus Aurelius, Epictetus
and Seneca lines) were left in place and are not marked.


## `quotes/catholic_saints.csv`

### Removed

| Quote | Why |
|---|---|
| "Be who God meant you to be and you will set the world on fire." (St. Catherine of Siena) | paraphrase of the Catherine of Siena line already in the pack |
| "In necessary things, unity; in doubtful things, liberty; in all things, charity." (St. Augustine) | 17th-century maxim (Rupertus Meldenius), not St. Augustine |
| "It is better to light one candle than to curse the darkness." (St. Francis of Assisi) | a proverb (motto of The Christophers), not a saying of St. Francis |
| "One life is all we have and we live it as we believe in living it. But to sacrifice what you are and to live without belief, that is a fate more terrible than dying." (St. Joan of Arc) | a line from Maxwell Anderson's 1946 play Joan of Lorraine, not St. Joan's own words |
| "Act as if everything depended on you; trust as if everything depended on God." (St. Ignatius of Loyola) | variant of the 'Pray as though…' saying already in the pack |
| "Our hearts were made for You, O Lord, and they are restless until they rest in You." (St. Augustine) | second translation of Confessions I.1, already in the pack |
| "I understood that all we accomplish, however brilliant, is worth nothing without love." (St. Thérèse of Lisieux) | second translation of a quote already in the pack |
| "Prayer is an aspiration of the heart. It is a simple glance directed to Heaven." (St. Thérèse of Lisieux) | second translation of a quote already in the pack |
| "At the end of our life, we shall all be judged by charity." (St. John of the Cross) | second translation of a quote already in the pack |
| "Where there is no love, put love, and you will draw out love." (St. John of the Cross) | second translation of a quote already in the pack |
| "Pray, hope, and don't worry." (St. Padre Pio) | shorter form of a quote already in the pack |
| "Don't spend your energies on things that generate worry, anxiety and anguish. Only one thing is necessary: Lift up your spirit, and love God." (St. Padre Pio) | second translation of a quote already in the pack |
| "There is more happiness in giving than there is in receiving." (St. Dominic) | this is Acts 20:35, not a saying of St. Dominic |

### Author changed

| Quote | Author: before → after |
|---|---|
| "Preach the Gospel at all times, and when necessary, use words." | St. Francis of Assisi → Attributed to St. Francis of Assisi |
| "Pray as though everything depended on God. Work as though everything depended on you." | St. Augustine → Attributed to St. Ignatius of Loyola |
| "To one who has faith, no explanation is necessary. To one without faith, no explanation is possible." | St. Thomas Aquinas → Attributed to St. Thomas Aquinas |
| "The measure of love is to love without measure." | St. Francis de Sales → St. Bernard of Clairvaux |
| "Start by doing what is necessary, then what is possible, and suddenly you are doing the impossible." | St. Francis of Assisi → Attributed to St. Francis of Assisi |
| "All the darkness in the world cannot extinguish the light of a single candle." | St. Francis of Assisi → Attributed to St. Francis of Assisi |
| "I am not afraid… I was born to do this." | St. Joan of Arc → Attributed to St. Joan of Arc |
| "Christ has no body now but yours. No hands, no feet on earth but yours." | St. Teresa of Ávila → Attributed to St. Teresa of Ávila |
| "Take care of your body as if you were going to live forever; and take care of your soul as if you were going to die tomorrow." | St. Augustine → Attributed to St. Augustine |
| "Lord, make me an instrument of Your peace." | St. Francis of Assisi → Attributed to St. Francis of Assisi |
| "For it is in giving that we receive." | St. Francis of Assisi → Attributed to St. Francis of Assisi |
| "Go forth and set the world on fire." | St. Ignatius of Loyola → Attributed to St. Ignatius of Loyola |
| "Teach us to give and not to count the cost." | St. Ignatius of Loyola → Attributed to St. Ignatius of Loyola |
| "Silence is God's first language." | St. John of the Cross → Attributed to St. John of the Cross |
| "In the dark night of the soul, bright flows the river of God." | St. John of the Cross → Attributed to St. John of the Cross |
| "Live simply, so that others may simply live." | St. Elizabeth Ann Seton → Attributed to St. Elizabeth Ann Seton |

### Source added

| Quote (author) | Source |
|---|---|
| "Faith is to believe what you do not see. The reward of faith is to see what you believe." (St. Augustine) | Sermon 43 |
| "Pray as though everything depended on God. Work as though everything depended on you." (Attributed to St. Ignatius of Loyola) | cf. Catechism of the Catholic Church 2834 |
| "Faith and reason are like two wings on which the human spirit rises to the contemplation of truth." (Pope St. John Paul II) | Fides et Ratio |
| "Christ be with me, Christ within me, Christ behind me, Christ before me." (St. Patrick) | St. Patrick's Breastplate |
| "You have made us for Yourself, O Lord, and our heart is restless until it rests in You." (St. Augustine) | Confessions I.1 |
| "Nothing is far from God." (St. Monica) | Confessions IX.11 |
| "The measure of love is to love without measure." (St. Bernard of Clairvaux) | On Loving God |
| "If you are what you should be, you will set the whole world ablaze!" (St. Catherine of Siena) | cf. Letter 368 |
| "Jesus, I trust in You." (St. Faustina Kowalska) | Diary 47 |
| "Late have I loved You, O Beauty ever ancient, ever new." (St. Augustine) | Confessions X.27 |
| "Never will anyone who says his Rosary every day be led astray. This is a statement that I would gladly sign with my blood." (St. Louis de Montfort) | The Secret of the Rosary |
| "My vocation is love." (St. Thérèse of Lisieux) | Story of a Soul |
| "Let nothing disturb you, let nothing frighten you. All things pass. God does not change. Patience achieves everything." (St. Teresa of Ávila) | Nada te turbe |
| "In the evening of life, we will be judged on love alone." (St. John of the Cross) | Sayings of Light and Love |
| "Where there is no love, put love — and you will find love." (St. John of the Cross) | Letter of 6 July 1591 |
| "God loves each of us as if there were only one of us." (St. Augustine) | cf. Confessions III.11 |
| "Lord, make me an instrument of Your peace." (Attributed to St. Francis of Assisi) | Peace Prayer |
| "For it is in giving that we receive." (Attributed to St. Francis of Assisi) | Peace Prayer |
| "God alone suffices." (St. Teresa of Ávila) | Nada te turbe |
| "All for the greater glory of God." (St. Ignatius of Loyola) | Motto of the Society of Jesus |
| "Love consists in sharing what one has and what one is with those one loves. Love ought to show itself in deeds more than in words." (St. Ignatius of Loyola) | Spiritual Exercises 230–231 |
| "Teach us to give and not to count the cost." (Attributed to St. Ignatius of Loyola) | Prayer for Generosity |
| "Take, Lord, and receive all my liberty, my memory, my understanding, and my entire will." (St. Ignatius of Loyola) | Spiritual Exercises 234 |
| "Wherever the bishop appears, there let the people be; as wherever Jesus Christ is, there is the Catholic Church." (St. Ignatius of Antioch) | Letter to the Smyrnaeans 8 |
| "For me, prayer is a surge of the heart; it is a simple look turned toward heaven." (St. Thérèse of Lisieux) | Story of a Soul |
| "My God, I choose all! I do not want to be a saint by halves." (St. Thérèse of Lisieux) | Story of a Soul |
| "The greater the sinner, the greater the right he has to My mercy." (St. Faustina Kowalska) | Diary 723 |
| "My Heart overflows with great mercy for souls, and especially for poor sinners." (St. Faustina Kowalska) | Diary 367 |
| "Help me, O Lord, that my eyes may be merciful, so that I may never suspect or judge from appearances, but look for what is beautiful in my neighbors' souls." (St. Faustina Kowalska) | Diary 163 |
| "O blood and water, which gushed forth from the Heart of Jesus as a fount of mercy for us, I trust in You." (St. Faustina Kowalska) | Diary 84 |


## `quotes/church_fathers.csv`

### Removed

| Quote | Why |
|---|---|
| "The blood of the martyrs is the seed of the Church." (Tertullian) | paraphrase of 'The blood of Christians is seed', already in the pack |
| "No one can have God as Father who does not have the Church as Mother." (St. Cyprian of Carthage) | second translation of a quote already in the pack |
| "In necessary things, unity; in doubtful things, liberty; in all things, charity." (St. Augustine of Hippo) | 17th-century maxim (Rupertus Meldenius), not St. Augustine |
| "The world is a book and those who do not travel read only one page." (St. Augustine of Hippo) | not found in St. Augustine's works |
| "Pray as though everything depended on God. Work as though everything depended on you." (St. Augustine of Hippo) | attributed to St. Ignatius of Loyola (CCC 2834), not a Church Father |
| "There is no saint without a past, no sinner without a future." (St. Augustine of Hippo) | adapted from Oscar Wilde (A Woman of No Importance), not St. Augustine |
| "We are writing these things so that our joy may be complete." (St. Clement of Rome) | this is 1 John 1:4, not St. Clement |
| "The Son of God became man so that we might become God." (St. Athanasius of Alexandria) | second translation of On the Incarnation 54, already in the pack |
| "God became man so that man might become god." (St. Athanasius of Alexandria) | second translation of On the Incarnation 54, already in the pack |
| "Good, better, best. Never let it rest. 'Til your good is better and your better is best." (St. Jerome) | a modern rhyme, not St. Jerome |
| "Be at peace with your own soul, then heaven and earth will be at peace with you." (St. Jerome) | this is St. Isaac the Syrian, who is already credited with it in the pack |
| "A good deed is never lost; he who sows courtesy reaps friendship, and he who plants kindness gathers love." (St. Basil the Great) | repeats two quotes already in the pack |
| "Be peaceful within yourself, and heaven and earth will be at peace with you." (St. Isaac the Syrian) | second translation of a quote already in the pack |
| "What the soul is in the body, let Christians be in the world." (Letter to Diognetus) | second translation of a quote already in the pack |

### Reworded

| Was | Change |
|---|---|
| "We should not accept in silence the benefactionsictions of God, but return thanks for them." | now "We should not accept in silence the benefactions of God, but return thanks for them." |

### Author changed

| Quote | Author: before → after |
|---|---|
| "Hope has two beautiful daughters; their names are Anger and Courage." | St. Augustine of Hippo → Attributed to St. Augustine of Hippo |
| "Hell is paved with priests' skulls." | St. John Chrysostom → Attributed to St. John Chrysostom |

### Source added

| Quote (author) | Source |
|---|---|
| "The glory of God is man fully alive." (St. Irenaeus of Lyons) | Against Heresies IV.20.7 |
| "The blood of Christians is seed." (Tertullian) | Apology 50 |
| "Christians are made, not born." (Tertullian) | Apology 18 |
| "What has Athens to do with Jerusalem?" (Tertullian) | Prescription Against Heretics 7 |
| "It is certain because it is impossible." (Tertullian) | On the Flesh of Christ 5 |
| "He cannot have God for his Father who has not the Church for his mother." (St. Cyprian of Carthage) | On the Unity of the Church 6 |
| "You have made us for Yourself, O Lord, and our heart is restless until it rests in You." (St. Augustine of Hippo) | Confessions I.1 |
| "Late have I loved You, O Beauty ever ancient, ever new." (St. Augustine of Hippo) | Confessions X.27 |
| "Faith is to believe what you do not see; the reward of this faith is to see what you believe." (St. Augustine of Hippo) | Sermon 43 |
| "Love, and do what you will." (St. Augustine of Hippo) | Homilies on the First Epistle of John 7.8 |
| "God loves each of us as if there were only one of us." (St. Augustine of Hippo) | cf. Confessions III.11 |
| "An unjust law is no law at all." (St. Augustine of Hippo) | On Free Choice of the Will I.5 |
| "Miracles are not contrary to nature, but only contrary to what we know about nature." (St. Augustine of Hippo) | cf. City of God XXI.8 |
| "Wherever the bishop appears, there let the people be; as wherever Jesus Christ is, there is the Catholic Church." (St. Ignatius of Antioch) | Letter to the Smyrnaeans 8 |
| "I am God's wheat, and I am ground by the teeth of wild beasts that I may be found pure bread of Christ." (St. Ignatius of Antioch) | Letter to the Romans 4 |
| "Stand firm, like an anvil under the hammer." (St. Ignatius of Antioch) | Letter to Polycarp 3 |
| "Eighty and six years have I served Him, and He never did me any injury: how then can I blaspheme my King and my Savior?" (St. Polycarp of Smyrna) | Martyrdom of Polycarp 9 |
| "He was made man that we might be made God." (St. Athanasius of Alexandria) | On the Incarnation 54 |
| "Ignorance of Scripture is ignorance of Christ." (St. Jerome) | Commentary on Isaiah, prologue |


## `quotes/virtues_and_wisdom.csv`

### Removed

| Quote | Why |
|---|---|
| "Integrity is doing the right thing even when no one is watching." (C.S. Lewis) | not found in C.S. Lewis's works |
| "Hardship often prepares an ordinary person for an extraordinary destiny." (C.S. Lewis) | from the 2010 film of The Voyage of the Dawn Treader, not Lewis's writing |
| "You are never too old to set another goal or to dream a new dream." (C.S. Lewis) | not found in C.S. Lewis's works |
| "We are what we believe we are." (C.S. Lewis) | not found in C.S. Lewis's works |

### Reworded

| Was | Change |
|---|---|
| "Peace is not merely the absence of war; it is the presence of justice." | now "True peace is not merely the absence of tension; it is the presence of justice." |

### Author changed

| Quote | Author: before → after |
|---|---|
| "Courage is the first of human qualities because it is the quality which guarantees the others." | Aristotle → Attributed to Aristotle |
| "We are what we repeatedly do. Excellence, then, is not an act, but a habit." | Aristotle → Will Durant |
| "Educating the mind without educating the heart is no education at all." | Aristotle → Attributed to Aristotle |
| "Patience is bitter, but its fruit is sweet." | Aristotle → Attributed to Aristotle |
| "Luck is what happens when preparation meets opportunity." | Seneca → Attributed to Seneca |
| "True peace is not merely the absence of tension; it is the presence of justice." | St. Augustine (paraphrase tradition) → Martin Luther King Jr. |
| "The measure of love is to love without measure." | St. Francis de Sales → St. Bernard of Clairvaux |
| "Bloom where you are planted." | St. Francis de Sales → Attributed to St. Francis de Sales |
| "Act as if everything depended on you; trust as if everything depended on God." | St. Ignatius of Loyola → Attributed to St. Ignatius of Loyola |
| "Go forth and set the world on fire." | St. Ignatius of Loyola → Attributed to St. Ignatius of Loyola |
| "Teach us to give and not to count the cost." | St. Ignatius of Loyola → Attributed to St. Ignatius of Loyola |
| "The only thing necessary for the triumph of evil is for good men to do nothing." | Edmund Burke → Attributed to Edmund Burke |
| "An investment in knowledge pays the best interest." | Benjamin Franklin → Attributed to Benjamin Franklin |
| "Humility is not thinking less of yourself, but thinking of yourself less." | C.S. Lewis → Rick Warren |
| "Faith is taking the first step even when you don't see the whole staircase." | Martin Luther King Jr. → Attributed to Martin Luther King Jr. |
| "Success is not final, failure is not fatal: it is the courage to continue that counts." | Winston Churchill → Attributed to Winston Churchill |
| "Attitude is a little thing that makes a big difference." | Winston Churchill → Attributed to Winston Churchill |
| "Continuous effort — not strength or intelligence — is the key to unlocking our potential." | Winston Churchill → Attributed to Winston Churchill |
| "Be at peace with your own soul, then heaven and earth will be at peace with you." | St. Jerome → St. Isaac the Syrian |
| "A room without books is like a body without a soul." | Cicero → Attributed to Cicero |

### Source added

| Quote (author) | Source |
|---|---|
| "We are what we repeatedly do. Excellence, then, is not an act, but a habit." (Will Durant) | The Story of Philosophy, summarising Aristotle |
| "True peace is not merely the absence of tension; it is the presence of justice." (Martin Luther King Jr.) | Stride Toward Freedom |
| "Peace is the tranquility of order." (St. Augustine) | City of God XIX.13 |
| "The measure of love is to love without measure." (St. Bernard of Clairvaux) | On Loving God |
| "Be who God meant you to be and you will set the world on fire." (St. Catherine of Siena) | paraphrase of Letter 368 |
| "In the evening of life, we will be judged on love alone." (St. John of the Cross) | Sayings of Light and Love |
| "Where there is no love, put love — and you will find love." (St. John of the Cross) | Letter of 6 July 1591 |
| "My vocation is love." (St. Thérèse of Lisieux) | Story of a Soul |
| "Let nothing disturb you, let nothing frighten you. All things pass. God does not change. Patience achieves everything." (St. Teresa of Ávila) | Nada te turbe |
| "Love ought to show itself in deeds more than in words." (St. Ignatius of Loyola) | Spiritual Exercises 230 |
| "Teach us to give and not to count the cost." (Attributed to St. Ignatius of Loyola) | Prayer for Generosity |
| "Humility is not thinking less of yourself, but thinking of yourself less." (Rick Warren) | The Purpose Driven Life |
| "Fairy tales do not tell children the dragons exist. Children already know that dragons exist. Fairy tales tell children the dragons can be killed." (G.K. Chesterton) | paraphrase of Tremendous Trifles |
| "The welfare of the people shall be the highest law." (Cicero) | De Legibus III.3 |


## `quotes/western_civilization.csv`

### Removed

| Quote | Why |
|---|---|
| "Carpe diem. Seize the day." (Horace) | contained in the fuller Horace quote already in the pack |
| "A nation can survive its fools, and even the ambitious. But it cannot survive treason from within." (Cicero) | from Taylor Caldwell's 1965 novel A Pillar of Iron, not Cicero |
| "Be who God meant you to be and you will set the world on fire." (St. Catherine of Siena) | paraphrase of the Catherine of Siena line already in the pack |
| "Veni, vidi, vici." (Julius Caesar) | Latin of 'I came, I saw, I conquered', already in the pack |
| "Alea iacta est." (Julius Caesar) | Latin of 'The die is cast', already in the pack |
| "The safety of the people shall be the highest law." (Cicero) | second translation of a quote already in the pack |
| "You are never too old to set another goal or to dream a new dream." (C.S. Lewis) | not found in C.S. Lewis's works |
| "We are what we believe we are." (C.S. Lewis) | not found in C.S. Lewis's works |
| "Hardship often prepares an ordinary person for an extraordinary destiny." (C.S. Lewis) | from the 2010 film of The Voyage of the Dawn Treader, not Lewis's writing |
| "Integrity is doing the right thing, even when no one is watching." (C.S. Lewis) | not found in C.S. Lewis's works |

### Author changed

| Quote | Author: before → after |
|---|---|
| "We are what we repeatedly do. Excellence, then, is not an act, but a habit." | Aristotle → Will Durant |
| "Educating the mind without educating the heart is no education at all." | Aristotle → Attributed to Aristotle |
| "It is the mark of an educated mind to be able to entertain a thought without accepting it." | Aristotle → Attributed to Aristotle |
| "Courage is the first of human qualities because it is the quality which guarantees the others." | Aristotle → Attributed to Aristotle |
| "Be kind, for everyone you meet is fighting a harder battle." | Plato → Attributed to Ian Maclaren |
| "Music gives a soul to the universe, wings to the mind, flight to the imagination." | Plato → Attributed to Plato |
| "Wise men speak because they have something to say; fools because they have to say something." | Plato → Attributed to Plato |
| "Good people do not need laws to tell them to act responsibly, while bad people will find a way around the laws." | Plato → Attributed to Plato |
| "The measure of a man is what he does with power." | Plato → Attributed to Plato |
| "Only the dead have seen the end of war." | Plato → George Santayana |
| "Luck is what happens when preparation meets opportunity." | Seneca → Attributed to Seneca |
| "Religion is regarded by the common people as true, by the wise as false, and by rulers as useful." | Seneca → Attributed to Seneca |
| "We have two ears and one mouth so that we can listen twice as much as we speak." | Epictetus → Attributed to Epictetus |
| "In necessary things, unity; in doubtful things, liberty; in all things, charity." | St. Augustine → Rupertus Meldenius |
| "Hope has two beautiful daughters: their names are Anger and Courage. Anger at the way things are, and Courage to see that they do not remain as they are." | St. Augustine → Attributed to St. Augustine |
| "The world is a book, and those who do not travel read only a page." | St. Augustine → Attributed to St. Augustine |
| "Right is right even if no one is doing it; wrong is wrong even if everyone is doing it." | St. Augustine → Attributed to St. Augustine |
| "Pray as though everything depended on God. Work as though everything depended on you." | St. Augustine → Attributed to St. Ignatius of Loyola |
| "To one who has faith, no explanation is necessary. To one without faith, no explanation is possible." | St. Thomas Aquinas → Attributed to St. Thomas Aquinas |
| "Lord, make me an instrument of Your peace." | St. Francis of Assisi → Attributed to St. Francis of Assisi |
| "Preach the Gospel at all times, and when necessary, use words." | St. Francis of Assisi → Attributed to St. Francis of Assisi |
| "It is in giving that we receive." | St. Francis of Assisi → Attributed to St. Francis of Assisi |
| "Start by doing what is necessary, then what is possible, and suddenly you are doing the impossible." | St. Francis of Assisi → Attributed to St. Francis of Assisi |
| "All the darkness in the world cannot extinguish the light of a single candle." | St. Francis of Assisi → Attributed to St. Francis of Assisi |
| "Go forth and set the world on fire." | St. Ignatius of Loyola → Attributed to St. Ignatius of Loyola |
| "Act as if everything depended on you; trust as if everything depended on God." | St. Ignatius of Loyola → Attributed to St. Ignatius of Loyola |
| "Christ has no body now but yours. No hands, no feet on earth but yours." | St. Teresa of Ávila → Attributed to St. Teresa of Ávila |
| "Judge a man by his questions rather than by his answers." | Voltaire → Pierre-Marc-Gaston, duc de Lévis |
| "The only thing necessary for the triumph of evil is for good men to do nothing." | Edmund Burke → Attributed to Edmund Burke |
| "Tell me and I forget. Teach me and I remember. Involve me and I learn." | Benjamin Franklin → Attributed to Benjamin Franklin |
| "An investment in knowledge pays the best interest." | Benjamin Franklin → Attributed to Benjamin Franklin |
| "E pur si muove. And yet it moves." | Galileo Galilei → Attributed to Galileo Galilei |
| "Tolerance is the virtue of the man without convictions." | G.K. Chesterton → Attributed to G.K. Chesterton |
| "Humility is not thinking less of yourself, but thinking of yourself less." | C.S. Lewis → Rick Warren |
| "Success is not final, failure is not fatal: it is the courage to continue that counts." | Winston Churchill → Attributed to Winston Churchill |
| "If you are going through hell, keep going." | Winston Churchill → Attributed to Winston Churchill |
| "To each there comes in their lifetime a special moment when they are figuratively tapped on the shoulder and offered the chance to do a very special thing, unique to them and fitted to their talents." | Winston Churchill → Attributed to Winston Churchill |

### Source added

| Quote (author) | Source |
|---|---|
| "The unexamined life is not worth living." (Socrates) | Plato, Apology 38a |
| "I know that I know nothing." (Socrates) | paraphrase of Plato, Apology 21d |
| "We are what we repeatedly do. Excellence, then, is not an act, but a habit." (Will Durant) | The Story of Philosophy, summarising Aristotle |
| "Only the dead have seen the end of war." (George Santayana) | Soliloquies in England |
| "The price good men pay for indifference to public affairs is to be ruled by evil men." (Plato) | paraphrase of Republic 347c |
| "Fortune favors the bold." (Virgil) | Aeneid X.284 |
| "Love conquers all." (Virgil) | Eclogues X.69 |
| "Dulce et decorum est pro patria mori." (Horace) | Odes III.2 |
| "While we speak, envious time will have fled. Seize the day." (Horace) | Odes I.11 |
| "The welfare of the people is the ultimate law." (Cicero) | De Legibus III.3 |
| "What is not good for the swarm is not good for the bee." (Marcus Aurelius) | Meditations VI.54 |
| "You have made us for Yourself, O Lord, and our heart is restless until it rests in You." (St. Augustine) | Confessions I.1 |
| "Faith is to believe what you do not see. The reward of faith is to see what you believe." (St. Augustine) | Sermon 43 |
| "Love, and do what you will." (St. Augustine) | Homilies on the First Epistle of John 7.8 |
| "God loves each of us as if there were only one of us." (St. Augustine) | cf. Confessions III.11 |
| "Late have I loved You, O Beauty ever ancient, ever new." (St. Augustine) | Confessions X.27 |
| "In necessary things, unity; in doubtful things, liberty; in all things, charity." (Rupertus Meldenius) | often misattributed to St. Augustine |
| "Pray as though everything depended on God. Work as though everything depended on you." (Attributed to St. Ignatius of Loyola) | cf. Catechism of the Catholic Church 2834 |
| "Lord, make me an instrument of Your peace." (Attributed to St. Francis of Assisi) | Peace Prayer |
| "It is in giving that we receive." (Attributed to St. Francis of Assisi) | Peace Prayer |
| "If you are what you should be, you will set the whole world ablaze!" (St. Catherine of Siena) | cf. Letter 368 |
| "All for the greater glory of God." (St. Ignatius of Loyola) | Motto of the Society of Jesus |
| "Love consists in sharing what one has and what one is with those one loves." (St. Ignatius of Loyola) | Spiritual Exercises 231 |
| "Let nothing disturb you, let nothing frighten you. All things pass. God does not change." (St. Teresa of Ávila) | Nada te turbe |
| "God alone suffices." (St. Teresa of Ávila) | Nada te turbe |
| "In the evening of life, we will be judged on love alone." (St. John of the Cross) | Sayings of Light and Love |
| "Where there is no love, put love — and you will find love." (St. John of the Cross) | Letter of 6 July 1591 |
| "My vocation is love." (St. Thérèse of Lisieux) | Story of a Soul |
| "Faith and reason are like two wings on which the human spirit rises to the contemplation of truth." (Pope St. John Paul II) | Fides et Ratio |
| "Do not be afraid." (Pope St. John Paul II) | Inaugural homily, 22 October 1978 |
| "The glory of God is man fully alive." (St. Irenaeus) | Against Heresies IV.20.7 |
| "The blood of the martyrs is the seed of the Church." (Tertullian) | paraphrase of Apology 50 |
| "What has Athens to do with Jerusalem?" (Tertullian) | Prescription Against Heretics 7 |
| "Judge a man by his questions rather than by his answers." (Pierre-Marc-Gaston, duc de Lévis) | Maximes et réflexions |
| "An unjust law is no law at all." (St. Augustine) | On Free Choice of the Will I.5 |
| "Fairy tales do not tell children the dragons exist. Children already know that dragons exist. Fairy tales tell children the dragons can be killed." (G.K. Chesterton) | paraphrase of Tremendous Trifles |
| "Humility is not thinking less of yourself, but thinking of yourself less." (Rick Warren) | The Purpose Driven Life |


## `quotes/faith_inspiration.csv`

### Author changed

| Quote | Author: before → after |
|---|---|
| "Preach the Gospel at all times, and when necessary, use words." | St. Francis of Assisi → Attributed to St. Francis of Assisi |
| "Pray as though everything depended on God. Work as though everything depended on you." | St. Augustine → Attributed to St. Ignatius of Loyola |
| "To one who has faith, no explanation is necessary. To one without faith, no explanation is possible." | St. Thomas Aquinas → Attributed to St. Thomas Aquinas |
| "Humility is not thinking less of yourself, but thinking of yourself less." | C.S. Lewis → Rick Warren |

### Source added

| Quote (author) | Source |
|---|---|
| "Faith is to believe what you do not see. The reward of faith is to see what you believe." (St. Augustine) | Sermon 43 |
| "Pray as though everything depended on God. Work as though everything depended on you." (Attributed to St. Ignatius of Loyola) | cf. Catechism of the Catholic Church 2834 |
| "Faith and reason are like two wings on which the human spirit rises to the contemplation of truth." (Pope St. John Paul II) | Fides et Ratio |
| "Humility is not thinking less of yourself, but thinking of yourself less." (Rick Warren) | The Purpose Driven Life |


## Other files

The same author corrections were applied to `Resources/sample_quotes.csv`,
`Resources/sample_quotes.txt`, `quotes/my_quotes_example.csv`, `quotes/my_quotes_example.txt`
and the built-in fallback list in `Services/QuoteSetManager.cs`. The built-in list was also
cut down to quotes with a traceable source or a long-standing attribution.
