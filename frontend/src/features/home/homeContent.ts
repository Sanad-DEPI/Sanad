export type SceneName = 'hero' | 'nile' | 'village' | 'water' | 'clinic' | 'school' | 'build' | 'harvest'

export interface NavItem {
  id: string
  label: string
}

export interface StatItem {
  value: number
  suffix: string
  label: string
}

export interface WorkItem {
  title: string
  text: string
  scene: SceneName
}

export interface CampaignItem {
  id: string
  type: string
  status: string
  place: string
  date: string
  title: string
  text: string
  raised: number
  goal: number
  reached: number
  affected: number
  scene: SceneName
}

export interface GoalItem {
  title: string
  text: string
  proof: string
  scenes: [SceneName, SceneName]
}

export interface VoiceItem {
  quote: string
  who: string
  scene: SceneName
}

export interface UpdateItem {
  date: string
  from: string
  title: string
  text: string
  place: string
  scene: SceneName
}

export interface HomeContent {
  brand: string
  nav: NavItem[]
  header: { donate: string; login: string; menu: string; close: string; switchTo: string; switchLabel: string }
  hero: {
    eyebrow: string
    title: string
    text: string
    cta: string
    alertLabel: string
    alertText: string
    donors: string
    give: {
      title: string
      once: string
      monthly: string
      other: string
      currency: string
      button: string
      note: string
      invalid: string
    }
  }
  impact: { title: string; text: string; year: string; stats: StatItem[] }
  partners: { title: string; names: string[] }
  work: { title: string; text: string; cta: string; listLabel: string; items: WorkItem[] }
  ticker: string
  campaigns: {
    title: string
    all: string
    raised: string
    reached: string
    affected: string
    donate: string
    details: string
    funded: string
    items: CampaignItem[]
  }
  goals: { title: string; text: string; items: GoalItem[] }
  voices: { title: string; text: string; items: VoiceItem[]; next: string; previous: string }
  updates: { title: string; all: string; read: string; items: UpdateItem[] }
  wall: { title: string; text: string; cta: string; items: string[] }
  footer: {
    text: string
    subscribeTitle: string
    emailLabel: string
    emailPlaceholder: string
    subscribe: string
    subscribed: string
    invalidEmail: string
    columns: { title: string; links: NavItem[] }[]
    rights: string
    privacy: string
    accessibility: string
  }
}

const ar: HomeContent = {
  brand: 'سَنَد',
  nav: [
    { id: 'campaigns', label: 'الحملات' },
    { id: 'impact', label: 'الأثر' },
    { id: 'approach', label: 'كيف نعمل' },
    { id: 'stories', label: 'حكايات' },
    { id: 'contact', label: 'تواصل' },
  ],
  header: {
    donate: 'تبرّع الآن',
    login: 'تسجيل الدخول',
    menu: 'القائمة',
    close: 'إغلاق',
    switchTo: 'English',
    switchLabel: 'التبديل إلى اللغة الإنجليزية',
  },
  hero: {
    eyebrow: 'أثرٌ يبدأ بلُطف',
    title: 'نصنع حياةً أفضل، بكم.',
    text: 'نكون إلى جوار الأسرة في أول ٤٨ ساعة، ونبقى معها بعد سنوات، حين تنصرف الكاميرات ويبقى الطريق طويلاً.',
    cta: 'كيف نعمل',
    alertLabel: 'حملة جارية',
    alertText: 'مياه نظيفة لقرى سوهاج، وقد تحقق أكثر من نصف الهدف',
    donors: 'متبرّع شهري',
    give: {
      title: 'ساهم بما تستطيع',
      once: 'مرة واحدة',
      monthly: 'شهرياً',
      other: 'مبلغ آخر بالجنيه المصري',
      currency: 'ج.م',
      button: 'تبرّع بمبلغ',
      note: 'التبرعات العامة تسمح لنا بالتحرك خلال ساعات، قبل أن نُعلن أي حملة.',
      invalid: 'من فضلك اكتب مبلغاً صحيحاً أكبر من صفر.',
    },
  },
  impact: {
    title: 'ماذا تغيّر في ٢٠٢٦',
    text: 'كل شخص يُحسب مرة واحدة فقط، مهما تعدّدت أشكال الدعم التي وصلته.',
    year: '٢٠٢٦',
    stats: [
      { value: 186000, suffix: '', label: 'شخصاً وصلهم الدعم' },
      { value: 27, suffix: '', label: 'حملة ومبادرة' },
      { value: 4320, suffix: '', label: 'بيتاً رُمّم بأيدي أهله' },
      { value: 52, suffix: '', label: 'ساعة حتى أول مساعدة' },
      { value: 88, suffix: '٪', label: 'من كل تبرّع يصل إلى البرامج' },
    ],
  },
  partners: {
    title: 'نعمل جنباً إلى جنب مع شركاء محليين في ١٤ محافظة',
    names: [
      'جمعية أهالي النوبة للتنمية',
      'شبكة صحة المرأة بالصعيد',
      'تعاونية صيادي البحيرة',
      'رابطة مزارعي الدلتا',
      'مؤسسة بنّائي الصعيد',
      'شبكة مياه سيناء',
      'جمعية تعليم الأحياء الشعبية',
      'اتحاد حِرفيي القاهرة',
    ],
  },
  work: {
    title: 'عونٌ اليوم، وسَنَدٌ للغد.',
    text: 'خمسة أشياء نفعلها في كل استجابة، مع شركاء يعيشون في المكان نفسه.',
    cta: 'كيف نعمل',
    listLabel: 'ما نقوم به',
    items: [
      { title: 'غذاء وإغاثة', text: 'تصل الأسرة سلة غذاء وماء ومستلزمات خلال أيام من لحظة البلاغ.', scene: 'nile' },
      { title: 'سكن آمن', text: 'نرمّم البيوت مع أهلها ونبنيها بطريقة أكثر أماناً تدوم لسنوات.', scene: 'village' },
      { title: 'مياه نظيفة', text: 'نُصلح الآبار والمحطات ونسلّمها للجنة من أهل القرية تحرص على بقائها تعمل.', scene: 'water' },
      { title: 'رعاية صحية', text: 'قوافل طبية وأدوية مجانية تصل إلى القرى البعيدة عن أقرب مستشفى.', scene: 'clinic' },
      { title: 'تعليم وتدريب', text: 'مدارس تُفتح من جديد، وحِرَف تُتعلَّم، ومهارات تبقى حين نرحل.', scene: 'school' },
    ],
  },
  ticker: 'من أول سلة غذاء · إلى آخر سقف يُبنى',
  campaigns: {
    title: 'حملات جارية',
    all: 'كل الحملات',
    raised: 'تم جمعها من',
    reached: 'وصلنا إلى',
    affected: 'المتضرّرون',
    donate: 'تبرّع',
    details: 'تفاصيل الحملة',
    funded: 'من الهدف',
    items: [
      {
        id: 'sohag-water',
        type: 'مياه',
        status: 'حملة جارية',
        place: 'سوهاج، صعيد مصر',
        date: '2026-11-18',
        title: 'مياه نظيفة لقرى سوهاج',
        text: 'نُصلح محطات المياه المعطّلة ونمدّ الأسر بمياه صالحة للشرب، ونسلّم كل محطة للجنة من أهل القرية.',
        raised: 4150000,
        goal: 7000000,
        reached: 38400,
        affected: 120000,
        scene: 'water',
      },
      {
        id: 'minya-homes',
        type: 'سكن',
        status: 'حملة جارية',
        place: 'المنيا، صعيد مصر',
        date: '2026-11-09',
        title: 'ترميم بيوت الأسر الأولى بالرعاية',
        text: 'نُرمّم السقوف والجدران مع أصحاب البيوت أنفسهم، وبأيدي بنّائين من القرية دُرّبوا على أساليب أكثر أماناً.',
        raised: 2380000,
        goal: 5500000,
        reached: 21700,
        affected: 64000,
        scene: 'build',
      },
      {
        id: 'aswan-health',
        type: 'صحة',
        status: 'على وشك الاكتمال',
        place: 'أسوان، جنوب مصر',
        date: '2026-10-27',
        title: 'قوافل علاج مجانية في قرى أسوان',
        text: 'أطباء وصيادلة يصلون كل أسبوع إلى القرى البعيدة، ومعهم الدواء والمتابعة لمن يحتاجها.',
        raised: 3910000,
        goal: 4600000,
        reached: 52300,
        affected: 90000,
        scene: 'clinic',
      },
      {
        id: 'fayoum-school',
        type: 'تعليم',
        status: 'على وشك الاكتمال',
        place: 'الفيوم، شمال الصعيد',
        date: '2026-10-14',
        title: 'حقيبة وكتاب لكل طفل في الفيوم',
        text: 'نجهّز الفصول بالمقاعد والكتب والأدوات، ونساند الأمهات اللواتي يُبقين أبناءهن في المدرسة.',
        raised: 1020000,
        goal: 1250000,
        reached: 14800,
        affected: 31000,
        scene: 'school',
      },
    ],
  },
  goals: {
    title: 'ما نطمح إليه بحلول ٢٠٢٧',
    text: 'أربعة أهداف للعام القادم. تحت كل هدف ما أنجزناه في ٢٠٢٦، لتحاسبونا عليها.',
    items: [
      {
        title: 'نصل إلى كل أسرة خلال ٤٨ ساعة',
        text: 'مخزون جاهز وفرق محلية مدرّبة، فتصل المساعدة قبل أن تشتدّ الأزمة.',
        proof: 'في ٢٠٢٦ وصلت أول مساعدة خلال ٥٢ ساعة',
        scenes: ['nile', 'harvest'],
      },
      {
        title: 'نرمّم ١٠٬٠٠٠ بيت بمعايير أمان أعلى',
        text: 'الأسرة هي من تختار ما يُرمَّم أولاً، وبنّاؤها من أهل المكان يضمنون أن يصمد البناء.',
        proof: 'رمّمنا ٤٬٣٢٠ بيتاً في ٢٠٢٦',
        scenes: ['build', 'village'],
      },
      {
        title: 'مياه نظيفة لـ ٣٠٠ ألف شخص',
        text: 'نُصلح الآبار والمضخات، ثم نسلّم كل واحدة للجنة محلية تحافظ عليها لسنوات.',
        proof: 'أعدنا ١٨ محطة مياه إلى العمل في سوهاج',
        scenes: ['water', 'harvest'],
      },
      {
        title: 'ندرّب ٢٬٠٠٠ شاب وشابة على حِرفة',
        text: 'تبقى المهارة في القرية بعد أن نغادرها، فتبدأ الاستجابة القادمة أسرع وأقرب.',
        proof: 'درّبنا ١٤٠ فنّياً في المنيا',
        scenes: ['school', 'build'],
      },
    ],
  },
  voices: {
    title: 'بكلمات شركائنا',
    text: 'تقود الجمعيات المحلية استجاباتنا، فسألناها كيف يبدو العمل معنا حقاً.',
    next: 'التالي',
    previous: 'السابق',
    items: [
      {
        quote: 'وصلت الأموال في اليوم نفسه. كنا في المراكب نحمل الماء والغذاء قبل أن تنتهي معظم الجهات من اجتماعها الأول.',
        who: 'جمعية أهالي النوبة للتنمية، أسوان',
        scene: 'nile',
      },
      {
        quote: 'لم يُصلحوا المضخات فقط، بل درّبوا ميكانيكيينا وتركوا اللجنة تدير. وبعد ثلاث سنوات ما زال الماء يجري.',
        who: 'رابطة مزارعي الدلتا، الشرقية',
        scene: 'water',
      },
      {
        quote: 'بنى المدرسة الجديدة بنّاؤون من قرانا. يمرّ الأطفال بها فيعرفون أن آباءهم هم من جعلوها آمنة.',
        who: 'مؤسسة بنّائي الصعيد، المنيا',
        scene: 'school',
      },
      {
        quote: 'نحن من اخترنا المراكب والمحرّكات. هذا الاحترام هو سبب عودة التعاونية كلها إلى الصيد في تسعة أشهر.',
        who: 'تعاونية صيادي البحيرة، دمياط',
        scene: 'harvest',
      },
    ],
  },
  updates: {
    title: 'آخر الأخبار',
    all: 'كل الحكايات والتحديثات',
    read: 'اقرأ',
    items: [
      {
        date: '2026-11-18',
        from: 'من حملة سوهاج',
        title: 'المياه تصل إلى معظم القرى المنقطعة',
        text: 'عادت ست محطات من أصل تسع إلى العمل، وتصل أقراص التنقية إلى القرى الباقية سيراً.',
        place: 'سوهاج',
        scene: 'water',
      },
      {
        date: '2026-11-09',
        from: 'من حملة المنيا',
        title: 'ثمانون بيتاً جاهزاً للتسليم',
        text: 'انتهى ترميم السقوف في ثلاث قرى، وتأكّد منها مهندس مستقل ووقّعت الأسر على استلامها.',
        place: 'المنيا',
        scene: 'build',
      },
      {
        date: '2026-10-27',
        from: 'من قوافل أسوان',
        title: 'القافلة الحادية عشرة تصل إلى الجزر النوبية',
        text: 'عالج الأطباء أكثر من ستمئة مريض في يوم واحد، وسُلّمت الأدوية الشهرية لكبار السن.',
        place: 'أسوان',
        scene: 'clinic',
      },
      {
        date: '2026-10-14',
        from: 'من حملة الفيوم',
        title: 'افتتاح فصلين جديدين في مدرسة قرية الشواشنة',
        text: 'جُهّز الفصلان بالمقاعد والسبّورات، وتعلّم فيهما خمسون طفلاً في الأسبوع الأول.',
        place: 'الفيوم',
        scene: 'school',
      },
      {
        date: '2026-09-30',
        from: 'من حملة الدلتا',
        title: 'موسم زراعة يعود إلى أصحابه',
        text: 'تسلّمت مئة وعشرون أسرة بذوراً وأسمدة قبل موعد الري بأسبوعين.',
        place: 'الشرقية',
        scene: 'harvest',
      },
      {
        date: '2026-09-12',
        from: 'من مبادرة الغذاء',
        title: 'اثنا عشر ألف سلة غذاء في رمضان المقبل',
        text: 'بدأنا التجهيز مبكراً مع شركاء من سبع محافظات لنضمن وصول كل سلة لأسرة مستحقة.',
        place: 'القاهرة',
        scene: 'nile',
      },
    ],
  },
  wall: {
    title: 'ماذا قال لنا الناس',
    text: 'كل تبرّع ينتهي بين يدي إنسان. هذه بعض كلماتهم، نشرناها بإذنهم.',
    cta: 'تبرّع الآن',
    items: [
      'ارتفع الماء حتى السقف. وبعد يومين جاء مركب فيه أرز وأقراص تنقية وغطاء.',
      'بئرنا جفّ شهوراً. والآن تُصلح اللجنة المضخة قبل أن تتعطل.',
      'في بيتي الجديد حديد داخل الجدران. وحين اهتزّت الأرض في الربيع، لم يسقط شيء.',
      'جاءت القافلة الطبية كل خميس. وعولج ابني من الحمّى قبل أن تشتد.',
      'وصلتنا البذور قبل المطر بأسبوعين. فكان أول حصاد كامل منذ العاصفة.',
      'فُتحت المدرسة من جديد على الجسر. احتاج الأطفال إلى مكان يجتمعون فيه.',
      'سألونا عمّا نحتاجه أولاً. لم يسألنا أحد هذا السؤال من قبل.',
    ],
  },
  footer: {
    text: 'عونٌ عاجل وسَنَدٌ طويل الأمد للأسر التي أرهقتها الأيام، بأيدي أهلها وبكرم من يقف إلى جانبهم.',
    subscribeTitle: 'تحديثات شهرية من الميدان على بريدك',
    emailLabel: 'البريد الإلكتروني',
    emailPlaceholder: 'name@example.com',
    subscribe: 'اشترك',
    subscribed: 'شكراً لك، سنراسلك مرة كل شهر.',
    invalidEmail: 'اكتب بريداً إلكترونياً صحيحاً.',
    columns: [
      {
        title: 'ساهم',
        links: [
          { id: 'donate', label: 'تبرّع' },
          { id: 'monthly', label: 'تبرّع شهرياً' },
          { id: 'campaigns', label: 'الحملات' },
          { id: 'partners', label: 'الشراكات' },
        ],
      },
      {
        title: 'عملنا',
        links: [
          { id: 'impact', label: 'الأثر' },
          { id: 'approach', label: 'كيف نعمل' },
          { id: 'stories', label: 'حكايات' },
          { id: 'reports', label: 'التقارير' },
        ],
      },
      {
        title: 'المؤسسة',
        links: [
          { id: 'about', label: 'من نحن' },
          { id: 'governance', label: 'الحوكمة' },
          { id: 'contact', label: 'تواصل معنا' },
          { id: 'media', label: 'الإعلام' },
        ],
      },
    ],
    rights: '© ٢٠٢٦ سَنَد. جميع الحقوق محفوظة.',
    privacy: 'الخصوصية',
    accessibility: 'إتاحة الموقع',
  },
}

const en: HomeContent = {
  brand: 'Sanad',
  nav: [
    { id: 'campaigns', label: 'Campaigns' },
    { id: 'impact', label: 'Impact' },
    { id: 'approach', label: 'Approach' },
    { id: 'stories', label: 'Stories' },
    { id: 'contact', label: 'Contact' },
  ],
  header: {
    donate: 'Donate now',
    login: 'Log in',
    menu: 'Menu',
    close: 'Close',
    switchTo: 'عربي',
    switchLabel: 'Switch to Arabic',
  },
  hero: {
    eyebrow: 'Impact through kindness',
    title: 'Making life better, through you.',
    text: 'We stand beside a family in the first 48 hours, and we are still there years later, long after the cameras have gone and the road is still long.',
    cta: 'How we work',
    alertLabel: 'Live campaign',
    alertText: 'Clean water for Sohag villages, already past the halfway mark',
    donors: 'monthly donors',
    give: {
      title: 'Give what you can',
      once: 'Give once',
      monthly: 'Monthly',
      other: 'Other amount in Egyptian pounds',
      currency: 'EGP',
      button: 'Donate',
      note: 'General gifts let us move within hours, before any campaign is announced.',
      invalid: 'Please enter a valid amount greater than zero.',
    },
  },
  impact: {
    title: 'What changed in 2026',
    text: 'Every person is counted once, however many kinds of help reached them.',
    year: '2026',
    stats: [
      { value: 186000, suffix: '', label: 'People reached' },
      { value: 27, suffix: '', label: 'Campaigns and projects' },
      { value: 4320, suffix: '', label: 'Homes repaired by their owners' },
      { value: 52, suffix: '', label: 'Hours to first help' },
      { value: 88, suffix: '%', label: 'Of every gift reaches programmes' },
    ],
  },
  partners: {
    title: 'Working alongside local partners in 14 governorates',
    names: [
      'Nubia Community Development Association',
      'Upper Egypt Women’s Health Network',
      'Lake Fishers Cooperative',
      'Delta Farmers Union',
      'Upper Egypt Builders Foundation',
      'Sinai Water Network',
      'Neighbourhood Education Association',
      'Cairo Craftspeople Union',
    ],
  },
  work: {
    title: 'Help today. Support for tomorrow.',
    text: 'Five things we do in every response, with partners who already live there.',
    cta: 'How we work',
    listLabel: 'What we do',
    items: [
      { title: 'Food and relief', text: 'Food, water and essentials reach families within days of the alert.', scene: 'nile' },
      { title: 'Safe homes', text: 'We repair homes with their families and rebuild them to a safer standard that lasts.', scene: 'village' },
      { title: 'Clean water', text: 'We repair wells and plants, then hand each one to a village committee that keeps it running.', scene: 'water' },
      { title: 'Health care', text: 'Free medical convoys and medicine reach villages far from the nearest hospital.', scene: 'clinic' },
      { title: 'Learning and training', text: 'Schools reopen, trades are learned, and skills stay when we leave.', scene: 'school' },
    ],
  },
  ticker: 'From the first food parcel · To the last roof rebuilt',
  campaigns: {
    title: 'Active campaigns',
    all: 'All campaigns',
    raised: 'raised of',
    reached: 'People reached',
    affected: 'People affected',
    donate: 'Donate',
    details: 'See the campaign',
    funded: 'funded',
    items: [
      {
        id: 'sohag-water',
        type: 'Water',
        status: 'Active campaign',
        place: 'Sohag, Upper Egypt',
        date: '2026-11-18',
        title: 'Clean water for Sohag villages',
        text: 'We are repairing broken water plants and bringing safe drinking water to families, handing each plant to a village committee.',
        raised: 4150000,
        goal: 7000000,
        reached: 38400,
        affected: 120000,
        scene: 'water',
      },
      {
        id: 'minya-homes',
        type: 'Housing',
        status: 'Active campaign',
        place: 'Minya, Upper Egypt',
        date: '2026-11-09',
        title: 'Repairing the homes of families most in need',
        text: 'We repair roofs and walls with the homeowners themselves, using village builders trained in safer methods.',
        raised: 2380000,
        goal: 5500000,
        reached: 21700,
        affected: 64000,
        scene: 'build',
      },
      {
        id: 'aswan-health',
        type: 'Health',
        status: 'Nearly funded',
        place: 'Aswan, Southern Egypt',
        date: '2026-10-27',
        title: 'Free medical convoys to Aswan villages',
        text: 'Doctors and pharmacists reach remote villages every week, with medicine and follow-up care for those who need it.',
        raised: 3910000,
        goal: 4600000,
        reached: 52300,
        affected: 90000,
        scene: 'clinic',
      },
      {
        id: 'fayoum-school',
        type: 'Education',
        status: 'Nearly funded',
        place: 'Fayoum, north of Upper Egypt',
        date: '2026-10-14',
        title: 'A school bag and a book for every child in Fayoum',
        text: 'We fit classrooms with desks, books and supplies, and support the mothers who keep their children in school.',
        raised: 1020000,
        goal: 1250000,
        reached: 14800,
        affected: 31000,
        scene: 'school',
      },
    ],
  },
  goals: {
    title: 'What we’re aiming for by 2027',
    text: 'Four goals for next year. Each one shows how far we got in 2026, so you can hold us to them.',
    items: [
      {
        title: 'Reach every family within 48 hours',
        text: 'Pre-positioned supplies and trained local teams mean help arrives before the crisis deepens.',
        proof: 'First help reached families in 52 hours in 2026',
        scenes: ['nile', 'harvest'],
      },
      {
        title: 'Rebuild 10,000 homes to a safer standard',
        text: 'Families choose what gets repaired first, and builders from their own village make sure it stands.',
        proof: 'Repaired 4,320 homes in 2026',
        scenes: ['build', 'village'],
      },
      {
        title: 'Bring clean water to 300,000 people',
        text: 'We repair wells and pumps, then hand each one to a local committee that keeps it running for years.',
        proof: 'Brought 18 water plants back into service in Sohag',
        scenes: ['water', 'harvest'],
      },
      {
        title: 'Train 2,000 young people in a trade',
        text: 'The skills stay in the village after we leave, so the next response starts faster and closer to home.',
        proof: 'Trained 140 technicians in Minya',
        scenes: ['school', 'build'],
      },
    ],
  },
  voices: {
    title: 'In our partners’ words',
    text: 'Local organisations lead our responses, so we asked them what working with us is actually like.',
    next: 'Next',
    previous: 'Previous',
    items: [
      {
        quote: 'The funds arrived the same day. We were on boats with water and food before most agencies had finished their first meeting.',
        who: 'Nubia Community Development Association, Aswan',
        scene: 'nile',
      },
      {
        quote: 'They did not just fix our pumps. They trained our mechanics and left the committee in charge. Three years on, the water still runs.',
        who: 'Delta Farmers Union, Sharqia',
        scene: 'water',
      },
      {
        quote: 'The new school was built by builders from our own villages. The children walk past it and know their fathers made it safe.',
        who: 'Upper Egypt Builders Foundation, Minya',
        scene: 'school',
      },
      {
        quote: 'We chose the boats and the engines ourselves. That respect is why the whole cooperative was fishing again in nine months.',
        who: 'Lake Fishers Cooperative, Damietta',
        scene: 'harvest',
      },
    ],
  },
  updates: {
    title: 'Latest updates',
    all: 'Stories and updates',
    read: 'Read',
    items: [
      {
        date: '2026-11-18',
        from: 'From the Sohag campaign',
        title: 'Water reaching most cut-off villages',
        text: 'Six of nine plants are running again, and purification tablets are being carried on foot to the rest.',
        place: 'Sohag',
        scene: 'water',
      },
      {
        date: '2026-11-09',
        from: 'From the Minya campaign',
        title: 'Eighty homes ready to hand over',
        text: 'Roof repairs are finished in three villages, checked by an independent engineer and signed off by the families.',
        place: 'Minya',
        scene: 'build',
      },
      {
        date: '2026-10-27',
        from: 'From the Aswan convoys',
        title: 'The eleventh convoy reaches the Nubian islands',
        text: 'Doctors treated more than six hundred patients in a single day, and monthly medicine was handed to elderly residents.',
        place: 'Aswan',
        scene: 'clinic',
      },
      {
        date: '2026-10-14',
        from: 'From the Fayoum campaign',
        title: 'Two new classrooms open in a village school',
        text: 'Both rooms were fitted with desks and boards, and fifty children were learning in them by the first week.',
        place: 'Fayoum',
        scene: 'school',
      },
      {
        date: '2026-09-30',
        from: 'From the Delta campaign',
        title: 'A planting season returns to its owners',
        text: 'One hundred and twenty families received seed and fertiliser two weeks before irrigation began.',
        place: 'Sharqia',
        scene: 'harvest',
      },
      {
        date: '2026-09-12',
        from: 'From the food initiative',
        title: 'Twelve thousand food parcels for next Ramadan',
        text: 'We started early with partners in seven governorates to make sure every parcel reaches a family in need.',
        place: 'Cairo',
        scene: 'nile',
      },
    ],
  },
  wall: {
    title: 'What people told us',
    text: 'Every gift ends up in someone’s hands. These are a few of their words, shared with their permission.',
    cta: 'Donate now',
    items: [
      'The water came up to the roof. Two days later a boat brought rice, tablets and a tarpaulin.',
      'Our well was dry for months. Now the committee fixes the pump before it breaks.',
      'My new house has steel in the walls. When the ground shook last spring, nothing fell.',
      'The medical convoy came every Thursday. My son’s fever was treated before it got worse.',
      'We got seed two weeks before the rain. It was the first full harvest since the storm.',
      'The school opened again on the embankment. The children needed somewhere to be.',
      'They asked us what we needed first. Nobody had asked us that before.',
    ],
  },
  footer: {
    text: 'Urgent relief and lasting support for families worn down by hard days, led by their own communities and powered by people who stand beside them.',
    subscribeTitle: 'Monthly field updates by email',
    emailLabel: 'Email',
    emailPlaceholder: 'name@example.com',
    subscribe: 'Subscribe',
    subscribed: 'Thank you, we will write once a month.',
    invalidEmail: 'Please enter a valid email address.',
    columns: [
      {
        title: 'Give',
        links: [
          { id: 'donate', label: 'Donate' },
          { id: 'monthly', label: 'Give monthly' },
          { id: 'campaigns', label: 'Campaigns' },
          { id: 'partners', label: 'Partnerships' },
        ],
      },
      {
        title: 'Our work',
        links: [
          { id: 'impact', label: 'Impact' },
          { id: 'approach', label: 'Approach' },
          { id: 'stories', label: 'Stories' },
          { id: 'reports', label: 'Reports' },
        ],
      },
      {
        title: 'Organisation',
        links: [
          { id: 'about', label: 'About' },
          { id: 'governance', label: 'Governance' },
          { id: 'contact', label: 'Contact' },
          { id: 'media', label: 'Media' },
        ],
      },
    ],
    rights: '© 2026 Sanad. All rights reserved.',
    privacy: 'Privacy',
    accessibility: 'Accessibility',
  },
}

export const homeContent: Record<'ar' | 'en', HomeContent> = { ar, en }
