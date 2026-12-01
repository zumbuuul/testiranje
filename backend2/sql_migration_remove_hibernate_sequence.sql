-- Run after deploying the NHibernate mappings that use each table's own
-- PostgreSQL IDENTITY sequence via SequenceIdentity(...).
-- This advances each identity sequence past existing rows before removing
-- the old shared hibernate_sequence.

BEGIN;

SELECT setval(
    'public.potrosac_id_seq',
    COALESCE((SELECT MAX(id) FROM public.potrosac), 1),
    EXISTS (SELECT 1 FROM public.potrosac)
);

SELECT setval(
    'public.potrosac_brojilo_veza_id_seq',
    COALESCE((SELECT MAX(id) FROM public.potrosac_brojilo_veza), 1),
    EXISTS (SELECT 1 FROM public.potrosac_brojilo_veza)
);

SELECT setval(
    'public.merenje_id_seq',
    COALESCE((SELECT MAX(id) FROM public.merenje), 1),
    EXISTS (SELECT 1 FROM public.merenje)
);

SELECT setval(
    'public.kvar_id_seq',
    COALESCE((SELECT MAX(id) FROM public.kvar), 1),
    EXISTS (SELECT 1 FROM public.kvar)
);

SELECT setval(
    'public.stanje_id_seq',
    COALESCE((SELECT MAX(id) FROM public.stanje), 1),
    EXISTS (SELECT 1 FROM public.stanje)
);

DROP SEQUENCE IF EXISTS public.hibernate_sequence;

COMMIT;
