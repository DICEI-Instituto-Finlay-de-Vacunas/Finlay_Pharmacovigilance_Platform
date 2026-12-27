import { Button } from '../ui/kit';
import { COMMON_SIGNS, WARNING_SIGNS } from './report/model';

const Box = ({ children }: { children: React.ReactNode }) => (
  <span className="mr-4 inline-flex items-center gap-1.5 whitespace-nowrap"><span className="inline-block size-3.5 border border-black" />{children}</span>
);
const Line = ({ label, grow = true }: { label: string; grow?: boolean }) => (
  <span className={`inline-flex items-end gap-2 ${grow ? 'grow' : ''}`}><span className="whitespace-nowrap">{label}</span><span className="h-6 min-w-24 grow border-b border-black" /></span>
);

/** The same questions, in the same order, for when there is no power. One side of a sheet. */
export default function PaperSheetPage() {
  return (
    <div className="mx-auto max-w-3xl bg-white px-6 py-4 text-[15px] leading-normal text-black print:max-w-none print:p-0 print:text-[10.5pt]">
      <style>{'@media print { @page { size: letter; margin: 10mm } body { background: #fff } }'}</style>
      <div className="mb-4 flex flex-wrap items-center gap-3 print:hidden">
        <Button onClick={() => window.print()}>Imprimir</Button>
        <p className="text-lg">Désela rellena a su médico de la familia: él la pasa a la plataforma.</p>
      </div>

      <h1 className="text-2xl font-bold">¿Algo no va bien después de una vacuna?</h1>
      <p>Farmacovigilancia · Instituto Finlay de Vacunas. Rellene lo que sepa. Si algo no lo sabe, déjelo en blanco.</p>
      {/* PENDIENTE DE VALIDAR: texto que deben aprobar los médicos del Instituto */}
      <p className="my-2 border-2 border-black p-2 font-bold">
        Si le cuesta respirar, convulsiona, se desmaya o se le hincha la cara: busque atención médica ahora mismo. La hoja puede esperar.
      </p>

      <h2 className="mt-3 text-lg font-bold">1. ¿Qué le pasa?</h2>
      <p className="leading-8">{[...WARNING_SIGNS, ...COMMON_SIGNS].map((s) => <Box key={s.key}>{s.label}</Box>)}</p>
      <p>Cuéntelo con sus palabras:</p>
      {[0, 1, 2].map((n) => <div key={n} className="h-7 border-b print:h-6 border-black" />)}

      <h2 className="mt-4 text-lg font-bold">2. ¿Qué vacuna le pusieron?</h2>
      <p className="flex flex-wrap items-end"><Box>No sé cuál</Box><Line label="Vacuna:" /></p>
      <p className="mt-2 flex flex-wrap items-end leading-8">¿Cuándo?&nbsp;&nbsp;<Box>Hoy</Box><Box>Ayer</Box><Box>Hace unos días</Box><Box>No me acuerdo</Box><Line label="Fecha:" /></p>

      <h2 className="mt-4 text-lg font-bold">3. ¿A quién le pasó?</h2>
      <p className="flex gap-4"><Line label="Nombre o iniciales:" /><Line label="Edad:" grow={false} /></p>
      <p className="mt-2 leading-8">Sexo:&nbsp;&nbsp;<Box>Mujer</Box><Box>Hombre</Box><Box>Prefiero no decirlo</Box></p>
      <p className="mt-1 flex gap-4"><Line label="Teléfono:" /><Line label="o correo:" /></p>
      <p className="mt-2 flex gap-4"><Line label="Municipio donde vive (si quiere):" /></p>

      <h2 className="mt-4 text-lg font-bold">Si tiene un minuto más (nada es obligatorio)</h2>
      <p className="flex gap-4"><Line label="Lote de la vacuna (está en la tarjeta):" /><Line label="¿Dónde lo vacunaron?" /></p>
      <p className="mt-2 leading-8">¿Ya lo vio un médico?&nbsp;&nbsp;<Box>No</Box><Box>En consulta</Box><Box>En urgencias</Box><Box>Está ingresado</Box></p>
      <p className="mt-1 flex gap-4"><Line label="¿Toma alguna medicina?" /></p>
      <p className="mt-2 flex gap-4"><Line label="¿Es alérgico a algo?" /><Line label="¿Tiene alguna enfermedad?" /></p>

      <div className="mt-5 border-2 border-black p-2 print:mt-3">
        <p className="font-bold">Para el médico</p>
        <p className="mt-1 flex gap-4"><Line label="Recibida el:" /><Line label="Pasada a la plataforma, código:" /></p>
      </div>
      <p className="mt-2 text-[13px] print:text-[10pt]">Esta hoja tiene datos de salud: entréguela en mano y no la deje a la vista. Una vez pasada, guárdela o destrúyala según la norma de su centro.</p>
    </div>
  );
}
