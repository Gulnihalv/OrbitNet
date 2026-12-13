/** OrbitNet bileşenleri — window.OrbitNet üzerinden sunulur.
 *  Koyu tema varsayılan; açık tema [data-theme="aydinlik"] ile gelir.
 *  Hiçbir bileşen sabit renk taşımaz, hepsi token okur. */

export type ButtonVariant = 'birincil' | 'ikincil' | 'sessiz';
export type Palette = 'verdant' | 'desert' | 'ice' | 'ember' | 'ocean';
export type PlanetState = 'kilit' | 'acik' | 'devam' | 'bitti';

export interface TopBarProps {
  active?: 'sohbet' | 'bolumler' | 'gunluk' | 'nasil';
  /** Tamamlanan ve toplam bölüm. MVP: 3. */
  chaptersDone?: number;
  chaptersTotal?: number;
  /** Kalan soru hakkı; girişsiz kullanıcıda da yazar. */
  remaining?: number;
  signedIn?: boolean;
  initial?: string;
  /** Telefon düzeni: menü bir butona geçer, ilerleme çubuğu düşer. */
  compact?: boolean;
}

export interface ButtonProps {
  variant?: ButtonVariant;
  href?: string;
  trailingIcon?: boolean;
  leadingIcon?: unknown;
  onClick?: () => void;
  disabled?: boolean;
  children?: unknown;
}

export interface ChapterMeterProps {
  /** Tamamlanan bölüm sayısı. */
  done: number;
  /** Toplam bölüm. MVP: 3. */
  total?: number;
  /** 0 tabanlı: o anki dilimi turuncuya boyar (quiz içinde soru sayacı olarak). */
  current?: number;
  label?: string;
  note?: string;
  /** Yalnızca çubuğu çizer; erişilebilir ad korunur. */
  bare?: boolean;
}

export interface PlanetProps {
  /** Beş paletten biri. */
  palette?: Palette;
  /** Tamsayı tohum: aynı tohum aynı gezegeni verir. */
  seed?: number;
  state?: PlanetState;
  /** Kenar uzunluğu (px). 72'nin altında "devam" yerine "acik" kullan. */
  size?: number;
  /** Verilirse gezegen bilgi taşır; verilmezse dekoratiftir. */
  alt?: string;
}

export interface ChapterCardProps {
  number: number;
  /** Bölümün adı. Gezegenin adı yoktur. */
  name: string;
  intro?: string;
  /** "2/3 görev · quiz bekliyor" biçiminde tek satır. */
  progress: string;
  state?: PlanetState;
  palette?: Palette;
  seed?: number;
  planetSize?: number;
  action?: { label: string; href?: string; variant?: ButtonVariant; disabled?: boolean };
}

export interface TaskCardProps {
  number: number;
  /** [GÖREV HEDEFİ] — tek cümle. */
  goal: string;
  state?: 'baslamadi' | 'devam' | 'tamamlandi';
  /** Seçim durumdan ayrıdır. */
  selected?: boolean;
  onClick?: () => void;
}

export interface TaskStepsProps {
  active?: 'oku' | 'sor' | 'uygula';
  steps?: Array<{ id: string; label: string; done?: boolean }>;
  onPick?: () => void;
}

export interface ExerciseProps {
  title?: string;
  /** Boşluğun öncesi ve sonrası; kod bloğu içinde akar. */
  before: string;
  after: string;
  solution: string;
  hint1?: string;
  hint2?: string;
  value?: string;
  state?: 'bos' | 'yanlis' | 'ipucu1' | 'ipucu2' | 'cozum' | 'dogru';
  /** Doğru cevabın puanı: ipucusuz 15, ipuculu 10, çözüm görüldüyse 0. */
  award?: number;
  onCheck?: () => void;
  onHint?: () => void;
  onSolution?: () => void;
  onRetry?: () => void;
}

export interface QuizOptionProps {
  state?: 'bos' | 'dogru' | 'yanlis';
  /** Seçimden sonra bütün şıklar kilitlenir. */
  locked?: boolean;
  onClick?: () => void;
  children?: unknown;
}

export interface QuizResultProps {
  state?: 'gecti' | 'kaldi' | 'kesildi';
  score?: number;
  total?: number;
  points?: number;
  palette?: Palette;
  seed?: number;
  onRetry?: () => void;
  onSkip?: () => void;
  continueHref?: string;
}

export interface ChapterCompleteProps {
  number: number;
  name: string;
  palette?: Palette;
  seed?: number;
  points?: number;
  chaptersDone?: number;
  chaptersTotal?: number;
  meterNote?: string;
  nextHref?: string;
  nextLabel?: string;
  onSkip?: () => void;
  children?: unknown;
}

export interface NoticeProps {
  tone?: 'sinyal' | 'hata' | 'limit' | 'bilgi';
  label?: string;
  /** role="status" ile duyurulsun mu. */
  live?: boolean;
  actions?: Array<{ label: string; href?: string; variant?: ButtonVariant; onClick?: () => void }>;
  children?: unknown;
}

export interface LinqMessageProps {
  /** Maskotun tek satırı, cevabın yalnızca üstünde. */
  voice?: string;
  streaming?: boolean;
  actions?: Array<{ label: string; onClick?: () => void }>;
  avatar?: string;
  children?: unknown;
}

export interface ComposerProps {
  placeholder?: string;
  note?: string;
  label?: string;
  rows?: number;
  disabled?: boolean;
  onSubmit?: (e: unknown) => void;
}

export interface StarterQuestionsProps {
  title?: string;
  /** En çok üç soru. */
  questions: string[];
  onPick?: () => void;
}

export interface ChatListProps {
  title?: string;
  items: Array<{ title: string; time: string; href?: string; active?: boolean }>;
  action?: { label: string; onClick?: () => void };
}

export interface SourceCardProps {
  n: number;
  title: string;
  path: string;
  /** İngilizce orijinalinden, çevrilmez. */
  quote?: string;
  href?: string;
  id?: string;
}
export interface SourceQuoteProps { path: string; children?: unknown }
export interface CiteChipProps { n: number; href?: string }
export interface StatTileProps { label: string; value: string; tone?: 'kum' | 'yesil' | 'mono' }
export interface BadgeProps { kind?: 'ilk-inis' | 'tam-quiz' | 'gizli'; src?: string; label: string }
export interface ToastProps { title: string; note?: string; art?: string; onDismiss?: () => void; dismissLabel?: string }
export interface StepFlowProps { label?: string; steps: Array<{ title: string; note: string; accent?: boolean }> }
export interface LoginPanelProps {
  title?: string; href?: string; buttonLabel?: string; kvkkHref?: string; children?: unknown;
}
export interface HorizonProps {
  /** Aynı sayfada ikinci bir ufuk varsa filtre kimliklerini ayırır. */
  idSuffix?: string;
}
export interface StarFieldProps {
  stars?: Array<[number, number, number, number, 'krem-100' | 'kum-sarisi']>;
}
