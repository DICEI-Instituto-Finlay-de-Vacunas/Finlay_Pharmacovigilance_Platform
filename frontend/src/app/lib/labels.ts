/** Words for the codes of the server. What nobody told is always "No informado". */
export const NOT_REPORTED = 'No informado';

const LABELS: Record<string, string> = {
  NotReported: NOT_REPORTED,
  Male: 'Hombre', Female: 'Mujer', Other: 'Otra persona',
  Self: 'La persona vacunada', Parent: 'Madre o padre', Doctor: 'Personal de salud',
  LeftArm: 'Brazo izquierdo', RightArm: 'Brazo derecho', LeftThigh: 'Muslo izquierdo', RightThigh: 'Muslo derecho',
  Primera: 'Primera', Segunda: 'Segunda', Tercera: 'Tercera', Refuerzo: 'Refuerzo', Única: 'Única',
  Recovered: 'Recuperado', Recovering: 'Mejorando', NotRecovered: 'No se ha recuperado', Fatal: 'Falleció',
  RecoveredWithSequelae: 'Recuperado con secuelas', Unknown: NOT_REPORTED,
  Mild: 'Leve', Moderate: 'Moderada', Severe: 'Fuerte',
  Serious: 'Grave', NonSerious: 'No grave',
  Submitted: 'Sin asignar', Reopened: 'Sin asignar', UnderReview: 'En revisión', Approved: 'Revisado y cerrado',
  Rejected: 'Repetido', Closed: 'Cerrado', Draft: 'Posible repetido',
  Web: 'Por la web', Paper: 'En papel', Phone: 'Por teléfono',
};

export const label = (code?: string | null) => (code ? (LABELS[code] ?? code) : NOT_REPORTED);
export const yesNo = (value?: boolean | null) => (value === true ? 'Sí' : value === false ? 'No' : NOT_REPORTED);

export const age = (months?: number | null) =>
  months == null ? NOT_REPORTED
    : months < 24 ? `${months} ${months === 1 ? 'mes' : 'meses'}`
    : `${Math.floor(months / 12)} años`;

export const CAUSALITY = [
  { value: 'Definitive', label: 'Definitiva' }, { value: 'Probable', label: 'Probable' }, { value: 'Possible', label: 'Posible' },
  { value: 'Improbable', label: 'Improbable' }, { value: 'NotEvaluable', label: 'No se puede evaluar' },
];
export const SIGNIFICANCE = [
  { value: 'MinorEvent', label: 'Evento menor' }, { value: 'ExpectedEvent', label: 'Evento esperado' },
  { value: 'ClinicallySignificantAndUnexpected', label: 'Importante e inesperado' }, { value: 'SeriousOrLifeThreatening', label: 'Grave o con riesgo para la vida' },
];
export const optionLabel = (options: { value: string; label: string }[], value: string) => options.find((o) => o.value === value)?.label ?? value;
